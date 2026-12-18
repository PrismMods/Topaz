namespace Topaz
{
    /* Whether a level start needs the full scene scan, or only the HUD one. Only the first
       start of a level in a loaded scene does: every later one is a retry of text already
       styled. isRestart can't tell that alone, because a retry after a fail in a custom
       level goes through scrController.ResetCustomLevel straight to scnGame.Play, never
       calling Restart, so it looked like a first entry and rescanned thousands of texts. */
    internal sealed class LevelSweepGate
    {
        private string _swept;

        internal bool NeedsFull(string key, bool isRestart, bool fromCheckpoint)
        {
            // Both styled their scene's text before: a checkpoint revive is the same scene, and a
            // Restart has always taken the HUD scan. Later fail-retries are retries of it too.
            if (isRestart || fromCheckpoint)
            {
                _swept = key;
                return false;
            }
            // No key (an unsaved editor level): never assume it is the one already swept.
            if (key != null && key == _swept) return false;
            _swept = key;
            return true;
        }

        internal void SceneUnloaded() => _swept = null;
    }
}
