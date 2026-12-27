extern alias ML;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using ML::MelonLoader;
using ML::MelonLoader.Utils;
using PrismLib.Bootstrap;

// release.sh stamps the version. HarmonyDontPatchAll: Topaz patches itself, and MelonLoader would patch it all again.
[assembly: MelonInfo(typeof(Topaz.LoaderMl), "Topaz", "1.5.0", "PrismMods", "https://github.com/PrismMods/Topaz")]
[assembly: MelonGame("7th Beat Games", "A Dance of Fire and Ice")]
[assembly: HarmonyDontPatchAll]

namespace Topaz
{
    /* Entry point of the MelonLoader build: Mods/Topaz.dll, shipped files in Mods/TopazFiles/,
       the player's in UserData/Topaz/ (see PrismModHost). MelonLoader has no switch and no reload.
       No field or signature here may use a PrismLib.UI or Facet type: the class loads before
       ResolvePayload can find them. */
    public sealed class LoaderMl : MelonMod
    {
        private PrismModHost _host;

        // Early: UMMBridge lists the UMM mods before OnInitializeMelon, so a copy retired there would still run.
        public override void OnEarlyInitializeMelon()
        {
            var host = _host = PrismModHost.Melon("Topaz", Info.Version, Path.GetDirectoryName(MelonEnvironment.ModsDirectory));
            host.Log = LoggerInstance.Msg;
            host.Warning = LoggerInstance.Warning;
            host.OtherMods = OtherMelons;
            host.ResolvePayload();
            PrismBootstrap.SyncUi();   // before anything names a PrismLib.UI type, as in Startup.cs
            host.ImportUserFiles();
            host.RetireUmmCopy();
        }

        public override void OnInitializeMelon() => Run(_host);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Run(PrismModHost host)
        {
            MainClass.Setup(host);
            MainClass.SetEnabled(true);
        }

        // On its own: Celestine's stand-in MelonLoader has no RegisteredMelons, and the caller catches that.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static IEnumerable<string> OtherMelons() => MelonBase.RegisteredMelons.Select(m => m.Info?.Name).ToList();

        public override void OnDeinitializeMelon() => MainClass.Unload();
    }
}
