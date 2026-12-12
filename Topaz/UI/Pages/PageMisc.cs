namespace Topaz.UI.Pages
{
    // What the Misc page says about updates.
    internal static class PageMisc
    {
        /* Already localized on return: the version tags interpolated in here mean the finished
           sentence can never be a table key, so each translatable piece is looked up on its own
           and the tag is appended around it. */
        internal static string StatusLine()
        {
            if (!UpdateChecker.Ready) return Loc.T("Update checks are not running");
            switch (UpdateChecker.Status)
            {
                case UpdateChecker.State.Checking:   return Loc.T("Checking…");
                case UpdateChecker.State.UpToDate:
                    return UpdateChecker.LatestTag == null
                        ? Loc.T("No builds published on this channel")
                        : Loc.T("Up to date") + " — " + UpdateChecker.LatestTag;
                case UpdateChecker.State.Available:  return Loc.T("Available") + ": " + UpdateChecker.LatestTag;
                case UpdateChecker.State.Installing: return Loc.T("Downloading…");
                case UpdateChecker.State.Installed:  return Loc.T("Installed — restart the game to apply");
                case UpdateChecker.State.Failed:     return Loc.T("Failed") + ": " + UpdateChecker.StatusMessage;
                default:                             return Loc.T("Not checked yet");
            }
        }

        // Null when there is nothing to install, so the poller can hide the button. The tag
        // is a placeholder rather than a prefix — Korean puts the version before the verb.
        internal static string ActionLabel()
        {
            if (!UpdateChecker.Ready || UpdateChecker.LatestTag == null) return null;
            if (UpdateChecker.Status == UpdateChecker.State.Installing) return null;
            if (UpdateChecker.Status == UpdateChecker.State.Installed) return null;
            return Loc.T(UpdateChecker.LatestIsNewer ? "Update to {0}" : "Switch to {0}")
                .Replace("{0}", UpdateChecker.LatestTag);
        }
    }
}
