#!/usr/bin/env python3
"""Mirror Quartz's key viewer runtime into Topaz/KeyViewer/Quartz.

  sync                  copy + transform every MIRROR.txt entry from Quartz's HEAD; base := HEAD;
                        write Lang/core.<lang>.json (the core Lang keys the mirrored code names);
                        delete files in the mirror folder that MIRROR.txt does not list
  --check [--strict]    re-transform each file at MIRROR.txt's base and diff against Topaz;
                        report unlisted files as extra
  --self-test           the script's own fixtures

Quartz is read through git (committed HEAD only), never its working tree.
QUARTZ=<path> overrides the Quartz checkout (default ../Quartz/Quartz-facet from the repo root).
Standard library only; run with python3 -I.
"""
import hashlib
import json
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
QUARTZ = os.path.abspath(os.environ.get("QUARTZ") or os.path.join(ROOT, "..", "Quartz", "Quartz-facet"))
MIRROR = os.path.join(ROOT, "Topaz", "KeyViewer", "Quartz")
MANIFEST = os.path.join(MIRROR, "MIRROR.txt")
TOPAZ_CSPROJ = os.path.join(ROOT, "Topaz", "Topaz.csproj")
Q_CSPROJ = "Quartz/Quartz.csproj"
Q_PREFIX = "Quartz/"  # manifest paths are relative to Quartz's project folder

# What Quartz's ImplicitUsings gives a netstandard2.1 project.
IMPLICIT_USINGS = ["System", "System.Collections.Generic", "System.IO", "System.Linq",
                   "System.Net.Http", "System.Threading", "System.Threading.Tasks"]
HEADER = ("// Mirrored from Quartz (GPL-3.0), {path} at {sha}. Authors: see THIRD-PARTY-NOTICES.md. "
          "Do not edit: run tools/mirror-quartz-kv.py.")
IMAGESHARP_RE = re.compile(r'<PackageReference\s+Include="SixLabors\.ImageSharp"\s+Version="([^"]+)"')
RENAME_RE = re.compile(r'(?<![\w.])Quartz(?=\.)')
# Core Lang: string literals shaped like Lang keys in mirrored code, copied from Quartz's core tables.
LANG_KEY_RE = re.compile(r'"([A-Z][A-Z0-9_]{2,})"')
CORE_LANGS = ["en-US", "ko-KR"]
CORE_LANG_SRC = "Resource/Export/Lang/%s.json"
CORE_LANG_DST = "Lang/core.%s.json"


class MirrorError(Exception):
    pass


# ---------------------------------------------------------------- manifest

class Manifest:
    def __init__(self):
        self.base = None
        self.files = []      # Quartz-relative paths (sources, Lang JSON, notices)
        self.libs = []       # (path, sha256)
        self.patches = []    # dict(name, file, old, new, why)


def parse_manifest(text):
    m = Manifest()
    cur = None
    for n, raw in enumerate(text.splitlines(), 1):
        line = raw.rstrip("\n")
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        if cur is not None and line.startswith(("old: ", "new: ", "why: ")):
            cur[line[:3]] = line[5:]
            continue
        parts = line.split()
        if parts[0] == "base" and len(parts) == 2:
            m.base = parts[1]
        elif parts[0] == "file" and len(parts) == 2:
            m.files.append(parts[1])
        elif parts[0] == "lib" and len(parts) == 4 and parts[2] == "sha256":
            m.libs.append((parts[1], parts[3]))
        elif parts[0] == "patch" and len(parts) == 3:
            cur = {"name": parts[1], "file": parts[2]}
            m.patches.append(cur)
            continue
        else:
            raise MirrorError("MIRROR.txt:%d: cannot parse: %s" % (n, line))
        cur = None
    for p in m.patches:
        for k in ("old", "new", "why"):
            if k not in p:
                raise MirrorError("patch %s: missing %s:" % (p["name"], k))
    return m


def set_base(text, sha):
    out, done = [], False
    for line in text.splitlines(True):
        if not done and line.startswith("base "):
            line, done = "base %s\n" % sha, True
        out.append(line)
    if not done:
        out.insert(0, "base %s\n" % sha)
    return "".join(out)


# ---------------------------------------------------------------- transforms

def _scan_string(s, i):
    """s[i] starts a string or char literal; return the index after it."""
    if s.startswith('"""', i) or (s[i] in "$" and '"""' in s[i:i + 6]):
        j = s.index('"', i)
        n = 0
        while j + n < len(s) and s[j + n] == '"':
            n += 1
        end = s.find('"' * n, j + n)
        return len(s) if end < 0 else end + n
    if s[i] == "'":
        j = i + 1
        while j < len(s) and s[j] != "'":
            j += 2 if s[j] == "\\" else 1
        return j + 1
    verbatim = False
    j = i
    while s[j] in "@$":
        verbatim |= s[j] == "@"
        j += 1
    j += 1  # opening quote
    while j < len(s):
        c = s[j]
        if verbatim and c == '"':
            if s.startswith('""', j):
                j += 2
                continue
            return j + 1
        if not verbatim and c == "\\":
            j += 2
            continue
        if c == '"':
            return j + 1
        j += 1
    return j


def _is_string_start(s, i):
    c = s[i]
    if c in "\"'":
        return True
    if c in "@$":
        k = i
        while k < len(s) and s[k] in "@$":
            k += 1
        return k < len(s) and s[k] == '"' and k - i <= 3
    return False


def _rename_code(s, i, in_hole):
    """Rename from s[i] until end (or the hole's closing brace). Returns (text, index)."""
    out, code, depth = [], [], 0

    def flush():
        out.append(RENAME_RE.sub("TopazKv", "".join(code)))
        code.clear()

    while i < len(s):
        c = s[i]
        if s.startswith("//", i):
            flush()
            j = s.find("\n", i)
            j = len(s) if j < 0 else j
            out.append(s[i:j])
            i = j
        elif s.startswith("/*", i):
            flush()
            j = s.find("*/", i + 2)
            j = len(s) if j < 0 else j + 2
            out.append(s[i:j])
            i = j
        elif _is_string_start(s, i):
            flush()
            k = i
            while s[k] in "@$":
                k += 1
            if "$" in s[i:k] and not s.startswith('"""', k):
                t, i = _rename_interpolated(s, i, "@" in s[i:k])
                out.append(t)
            else:
                j = _scan_string(s, i)
                out.append(s[i:j])
                i = j
        elif in_hole and c == "{":
            depth += 1
            code.append(c)
            i += 1
        elif in_hole and c == "}":
            if depth == 0:
                break
            depth -= 1
            code.append(c)
            i += 1
        else:
            code.append(c)
            i += 1
    flush()
    return "".join(out), i


def _rename_interpolated(s, i, verbatim):
    """s[i] starts $"..." / $@"..."; literal parts kept, holes renamed."""
    k = i
    while s[k] in "@$":
        k += 1
    out = [s[i:k + 1]]
    j = k + 1
    lit = []
    while j < len(s):
        c = s[j]
        if c == "{" and s.startswith("{{", j):
            lit.append("{{")
            j += 2
        elif c == "}" and s.startswith("}}", j):
            lit.append("}}")
            j += 2
        elif c == "{":
            out.append("".join(lit) + "{")
            lit = []
            t, j = _rename_code(s, j + 1, True)
            out.append(t)
            if j < len(s):
                out.append("}")
                j += 1
        elif not verbatim and c == "\\":
            lit.append(s[j:j + 2])
            j += 2
        elif c == '"':
            if verbatim and s.startswith('""', j):
                lit.append('""')
                j += 2
                continue
            lit.append('"')
            j += 1
            break
        else:
            lit.append(c)
            j += 1
    out.append("".join(lit))
    return "".join(out), j


def rename(src):
    return _rename_code(src, 0, False)[0]


def add_header_and_usings(src, path, sha):
    nl = "\r\n" if "\r\n" in src else "\n"
    bom = ""
    if src.startswith("﻿"):
        bom, src = "﻿", src[1:]
    lines = src.split(nl)
    head = []
    if lines and lines[0].lstrip().startswith("#nullable"):
        head.append(lines.pop(0))
    elif not re.search(r"^\s*#nullable\b", src, re.M):
        head.append("#nullable enable warnings")
    have = set(re.findall(r"^\s*using\s+([\w.]+)\s*;", src, re.M))
    head += ["using %s;" % u for u in IMPLICIT_USINGS if u not in have]
    return bom + nl.join([HEADER.format(path=path, sha=sha)] + head + lines)


def harmony_hits(text):
    return "HarmonyPatch" in text or "Harmony." in text


def apply_patches(text, patches):
    """Returns (text, [missed patch names])."""
    missed = []
    for p in patches:
        if text.count(p["old"]) != 1:
            missed.append(p["name"])
            continue
        text = text.replace(p["old"], p["new"])
    return text, missed


def transform(rel, data, sha, patches):
    """rel: manifest path; data: bytes. Returns (bytes, missed)."""
    if not rel.endswith(".cs"):
        return data, []
    src = data.decode("utf-8")
    if harmony_hits(src):
        raise MirrorError("refused: %s mentions Harmony (Topaz patches its whole assembly)" % rel)
    out = add_header_and_usings(rename(src), Q_PREFIX + rel, sha)
    out, missed = apply_patches(out, [p for p in patches if p["file"] == rel])
    return out.encode("utf-8"), missed


# ---------------------------------------------------------------- git / io

def git(*args, binary=False):
    r = subprocess.run(["git", "-C", QUARTZ] + list(args), capture_output=True)
    if r.returncode != 0:
        raise MirrorError("git %s: %s" % (" ".join(args), r.stderr.decode(errors="replace").strip()))
    return r.stdout if binary else r.stdout.decode()


def q_show(sha, rel):
    return git("show", "%s:%s%s" % (sha, Q_PREFIX, rel), binary=True)


def q_exists(sha, rel):
    r = subprocess.run(["git", "-C", QUARTZ, "cat-file", "-e", "%s:%s%s" % (sha, Q_PREFIX, rel)],
                       capture_output=True)
    return r.returncode == 0


def sha256(data):
    return hashlib.sha256(data).hexdigest()


def imagesharp(text):
    m = IMAGESHARP_RE.search(text)
    return m.group(1) if m else None


def read(path):
    try:
        with open(path, "rb") as f:
            return f.read()
    except FileNotFoundError:
        return None


def extras(m, root):
    """Files under root that the manifest does not list (MIRROR.txt, README.md and the core Lang belong to the folder)."""
    known = set(m.files) | {rel for rel, _ in m.libs} | {"MIRROR.txt", "README.md"} | {CORE_LANG_DST % l for l in CORE_LANGS}
    out = []
    for d, _, names in os.walk(root):
        for n in names:
            rel = os.path.relpath(os.path.join(d, n), root).replace(os.sep, "/")
            if rel not in known and n != ".DS_Store":
                out.append(rel)
    return sorted(out)


def core_subset(keys, table, lang):
    """The core Lang file: the keys the code names that Quartz's core table has, as a string."""
    sub = {k: table[k] for k in sorted(keys) if isinstance(table.get(k), str)}
    return json.dumps({lang: sub}, ensure_ascii=False, indent=2) + "\n"


def core_lang(m, sha):
    """{dst path: bytes} for every core Lang file, built from Quartz at sha."""
    keys = set()
    for rel in m.files:
        if rel.endswith(".cs"):
            keys |= set(LANG_KEY_RE.findall(q_show(sha, rel).decode("utf-8")))
    out = {}
    for lang in CORE_LANGS:
        table = json.loads(q_show(sha, CORE_LANG_SRC % lang).decode("utf-8-sig"))[lang]
        out[CORE_LANG_DST % lang] = core_subset(keys, table, lang).encode("utf-8")
    return out


def lang_gone(rel, have, want):
    """lang-missing lines for the keys the old core Lang file has and the new one lacks."""
    if have is None:
        return []
    lang = rel[len("Lang/core."):-len(".json")]
    gone = set(json.loads(have.decode("utf-8")).get(lang, {})) - set(json.loads(want.decode("utf-8"))[lang])
    return ["lang-missing %s %s" % (lang, k) for k in sorted(gone)]


def load_manifest():
    data = read(MANIFEST)
    if data is None:
        raise MirrorError("no manifest at %s" % MANIFEST)
    return data.decode(), parse_manifest(data.decode())


# ---------------------------------------------------------------- commands

def cmd_sync():
    text, m = load_manifest()
    head = git("rev-parse", "HEAD").strip()
    writes = {}
    for rel in m.files:
        if not q_exists(head, rel):
            raise MirrorError("Quartz HEAD has no %s" % rel)
        out, missed = transform(rel, q_show(head, rel), head, m.patches)
        if missed:
            raise MirrorError("patch-miss %s" % " ".join(missed))
        writes[rel] = out
    for rel, want in m.libs:
        data = q_show(head, rel)
        if sha256(data) != want:
            raise MirrorError("lib %s: Quartz's sha256 %s differs from MIRROR.txt; update the pin on purpose"
                              % (rel, sha256(data)))
        writes[rel] = data
    writes.update(core_lang(m, head))
    known = set(m.files)
    for p in m.patches:
        if p["file"] not in known:
            raise MirrorError("patch %s names %s, which is not a manifest file" % (p["name"], p["file"]))
    qv = imagesharp(git("show", "HEAD:" + Q_CSPROJ))
    tv = imagesharp((read(TOPAZ_CSPROJ) or b"").decode())
    if qv != tv:
        raise MirrorError("SixLabors.ImageSharp: Quartz %s, Topaz %s" % (qv, tv))
    for rel, data in writes.items():
        dst = os.path.join(MIRROR, rel)
        if rel.startswith("Lang/core."):
            for line in lang_gone(rel, read(dst), data):
                print(line)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        if read(dst) != data:
            with open(dst, "wb") as f:
                f.write(data)
    for rel in extras(m, MIRROR):
        os.remove(os.path.join(MIRROR, rel))
        print("removed %s" % rel)
    with open(MANIFEST, "w") as f:
        f.write(set_base(text, head))
    print("synced %d files at %s" % (len(writes), head))
    return 0


def cmd_check(strict):
    _, m = load_manifest()
    if not m.base:
        raise MirrorError("MIRROR.txt has no base")
    head = git("rev-parse", "HEAD").strip()
    bad = []
    for rel in m.files:
        if not q_exists(m.base, rel):
            bad.append("drift %s" % rel)
            continue
        out, missed = transform(rel, q_show(m.base, rel), m.base, m.patches)
        bad += ["patch-miss %s" % n for n in missed]
        if read(os.path.join(MIRROR, rel)) != out:
            bad.append("drift %s" % rel)
    for rel, want in m.libs:
        if sha256(read(os.path.join(MIRROR, rel)) or b"") != want:
            bad.append("drift %s" % rel)
    for rel, want in core_lang(m, m.base).items():
        have = read(os.path.join(MIRROR, rel))
        if have != want:
            bad.append("drift %s" % rel)
            bad += lang_gone(rel, have, want)
    bad += ["extra %s" % rel for rel in extras(m, MIRROR)]
    warn = []
    if head != m.base:
        changed = set(git("diff", "--name-only", m.base, head, "--", Q_PREFIX).split())
        warn += ["upstream-changed %s since %s" % (rel, m.base[:12])
                 for rel in m.files + [l[0] for l in m.libs] + [CORE_LANG_SRC % l for l in CORE_LANGS]
                 if Q_PREFIX + rel in changed]
    for rel, want in m.libs:
        if not q_exists(head, rel) or sha256(q_show(head, rel)) != want:
            w = "upstream-changed %s since %s" % (rel, m.base[:12])
            if w not in warn:
                warn.append(w)
    qv = imagesharp(git("show", "HEAD:" + Q_CSPROJ))
    tv = imagesharp((read(TOPAZ_CSPROJ) or b"").decode())
    if qv != tv:
        warn.append("upstream-changed SixLabors.ImageSharp %s (Topaz %s)" % (qv, tv))
    for line in bad + warn:
        print(line)
    if bad or (strict and warn):
        return 1
    print("clean")
    return 0


def cmd_self_test():
    fails = []

    def eq(name, got, want):
        if got != want:
            fails.append("%s: got %r want %r" % (name, got, want))

    eq("namespace", rename("namespace Quartz.Features.KeyViewer;"), "namespace TopazKv.Features.KeyViewer;")
    eq("using", rename("using Quartz.Core;"), "using TopazKv.Core;")
    eq("qualified", rename("x = Quartz.Core.MainCore.Root;"), "x = TopazKv.Core.MainCore.Root;")
    eq("global::", rename("global::Quartz.Core.Diag.Ignore(e);"), "global::TopazKv.Core.Diag.Ignore(e);")
    for keep in ['s = "Quartz.KeyViewer.Js." + name;', 's = @"Quartz.X";', "// Quartz.Y",
                 "/* Quartz.Z */", "new GameObject(\"QuartzKeyViewerCanvas\")", "QuartzKeyViewerCanvas.x",
                 "KvExportFormat.Quartz.ToString()", "f == KvExportFormat.Quartz;", "c = '\"'; d = Quartz",
                 's = @"a""Quartz.b""";', 's = """\n Quartz.Raw "q"\n""";']:
        eq("keep " + keep, rename(keep), keep)
    eq("char quote", rename("c = '\"'; Quartz.Core.X();"), "c = '\"'; TopazKv.Core.X();")
    eq("escaped quote", rename('s = "a\\"Quartz.b"; Quartz.C.D();'), 's = "a\\"Quartz.b"; TopazKv.C.D();')
    eq("hole", rename('s = $"Quartz.A {Quartz.Core.X(\"Quartz.B\")} {{Quartz.C}}";'),
       's = $"Quartz.A {TopazKv.Core.X(\"Quartz.B\")} {{Quartz.C}}";')
    eq("nested hole", rename('s = $"{(a ? $"{Quartz.X.Y}" : "Quartz.Z")}";'),
       's = $"{(a ? $"{TopazKv.X.Y}" : "Quartz.Z")}";')
    eq("verbatim hole", rename('s = $@"Quartz.A\\{Quartz.B.C}";'), 's = $@"Quartz.A\\{TopazKv.B.C}";')
    eq("after literal", rename('a("x"); Quartz.Game.KeyBindSync.Raise();'),
       'a("x"); TopazKv.Game.KeyBindSync.Raise();')

    hdr = HEADER.format(path="Quartz/A.cs", sha="abc")
    usings = ["using %s;" % u for u in IMPLICIT_USINGS]
    eq("nullable first", add_header_and_usings("#nullable enable\nnamespace N;\n", "Quartz/A.cs", "abc"),
       "\n".join([hdr, "#nullable enable"] + usings + ["namespace N;", ""]))
    eq("no nullable", add_header_and_usings("// keep me\nnamespace N;", "Quartz/A.cs", "abc"),
       "\n".join([hdr, "#nullable enable warnings"] + usings + ["// keep me", "namespace N;"]))
    got = add_header_and_usings("#nullable enable\nusing System;\nusing System.Linq;\n", "Quartz/A.cs", "abc")
    eq("no duplicate usings", got.count("using System;") + got.count("using System.Linq;"), 2)

    p = {"name": "twice", "file": "A.cs", "old": "x()", "new": "y()", "why": "t"}
    eq("patch twice", apply_patches("x(); x();", [p])[1], ["twice"])
    eq("patch none", apply_patches("z();", [p])[1], ["twice"])
    eq("patch once", apply_patches("x(); z();", [p]), ("y(); z();", []))

    try:
        transform("A.cs", b"[HarmonyPatch(typeof(X))] class A {}", "abc", [])
        fails.append("harmony: not refused")
    except MirrorError:
        pass
    try:
        transform("A.cs", b"class A { void F() { Harmony.UnpatchAll(); } }", "abc", [])
        fails.append("harmony.: not refused")
    except MirrorError:
        pass

    mf = parse_manifest("base abc\nfile A.cs\nlib libs/J.dll sha256 00\n"
                        "patch p A.cs\nold: a b\nnew: c\nwhy: because\nfile B.json\n")
    eq("manifest", (mf.base, mf.files, mf.libs, mf.patches[0]["old"]),
       ("abc", ["A.cs", "B.json"], [("libs/J.dll", "00")], "a b"))
    import tempfile
    with tempfile.TemporaryDirectory() as d:
        for rel in ["MIRROR.txt", "README.md", "A.cs", "libs/J.dll", "Old.cs", "sub/New.cs"]:
            os.makedirs(os.path.dirname(os.path.join(d, rel)), exist_ok=True)
            open(os.path.join(d, rel), "w").close()
        eq("extras", extras(mf, d), ["Old.cs", "sub/New.cs"])
    keys = set(LANG_KEY_RE.findall('a = Tr("KEY_A", "x"); b = "MOUSE1"; c = "Ab"; d = "AB";'))
    eq("lang keys", sorted(keys), ["KEY_A", "MOUSE1"])
    eq("core subset", core_subset(keys, {"KEY_A": "A", "OTHER": "O", "0X": ["n"]}, "en-US"),
       '{\n  "en-US": {\n    "KEY_A": "A"\n  }\n}\n')
    eq("lang gone", lang_gone("Lang/core.en-US.json", b'{"en-US": {"A": "a", "B": "b"}}', b'{"en-US": {"A": "a"}}'),
       ["lang-missing en-US B"])
    eq("lang gone none", lang_gone("Lang/core.en-US.json", None, b'{"en-US": {}}'), [])
    eq("set_base", set_base("# c\nbase old\nfile A.cs\n", "new"), "# c\nbase new\nfile A.cs\n")

    for f in fails:
        print("FAIL " + f)
    print("mirror self-test: %s" % ("FAIL" if fails else "PASS"))
    return 1 if fails else 0


def main(argv):
    try:
        if argv == ["sync"]:
            return cmd_sync()
        if argv and argv[0] == "--check" and set(argv[1:]) <= {"--strict"}:
            return cmd_check("--strict" in argv)
        if argv == ["--self-test"]:
            return cmd_self_test()
    except MirrorError as e:
        print("error: %s" % e, file=sys.stderr)
        return 2
    print(__doc__, file=sys.stderr)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
