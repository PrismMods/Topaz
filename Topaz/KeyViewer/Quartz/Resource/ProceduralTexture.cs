// Mirrored from Quartz (GPL-3.0), Quartz/Resource/ProceduralTexture.cs at ed2f5ff9ce77b2b9ae55ad9963bd84a89fbed28d. Authors: see THIRD-PARTY-NOTICES.md. Do not edit: run tools/mirror-quartz-kv.py.
#nullable enable warnings
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace TopazKv.Resource;
public static class ProceduralTexture {
    public delegate float CoverageFn(float x, float y);
    public static Texture2D Circle(int radius) {
        float c = radius - 0.5f;
        return Generate(radius * 2, (x, y) => CircleCoverage(x - c, y - c, radius));
    }
    public static Texture2D CircleHalfTop(int radius) {
        float c = radius - 0.5f;
        return Generate(radius * 2, (x, y) => y <= c ? 1f : CircleCoverage(x - c, y - c, radius));
    }
    public static Texture2D CircleOutline(int radius, int stroke) {
        float c = radius - 0.5f;
        return Generate(radius * 2, (x, y) => {
            float d = Mathf.Sqrt(((x - c) * (x - c)) + ((y - c) * (y - c)));
            float outer = Mathf.Clamp01(radius - d + 0.5f);
            float inner = Mathf.Clamp01(radius - stroke - d + 0.5f);
            return outer - inner;
        });
    }
    private static float CircleCoverage(float dx, float dy, float radius) {
        float d = Mathf.Sqrt((dx * dx) + (dy * dy));
        return Mathf.Clamp01(radius - d + 0.5f);
    }
    private static Texture2D Generate(int size, CoverageFn coverage) {
        Texture2D tex = new(size, size, TextureFormat.RGBA32, false, true);
        Color32[] pixels = new Color32[size * size];
        for(int y = 0; y < size; y++) {
            for(int x = 0; x < size; x++) {
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(coverage(x, y)) * byte.MaxValue);
                pixels[(y * size) + x] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, alpha);
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply(false, true);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        return tex;
    }
}
