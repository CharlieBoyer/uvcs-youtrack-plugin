// *************************************************
// MMG.PlasticExtensions.YouTrackPlugin.IYouTrackExtensionConfigFacade.cs
// Last Modified: 09/09/2019 11:17 AM
// Modified By: Diego Bustamante (dbustamante)
// *************************************************

using System;
using System.Collections.Generic;
using Codice.Client.IssueTracker;

namespace EVS.PlasticExtensions.YouTrackPlugin.Core.Services
{
    public interface IYouTrackExtensionConfigFacade
    {
        string BranchPrefix { get; }
        Uri HostUri { get; }
        Uri WebGuiRootUrl { get; }
        string UsernameMapping { get; }

        /// <summary>
        /// Name of the YouTrack issue field that holds the assignee(s), as returned by the YouTrack API
        /// (the field's display name — it may be localized, e.g. "Assignees" in English, another name in
        /// other UI languages). Defaults to "Assignees"; "Assignee" is used as a fallback.
        /// </summary>
        string AssigneeFieldName { get; }

        /// <summary>
        /// Domain used to build the assignee email address (&lt;login&gt;@&lt;domain&gt;). Empty keeps the
        /// legacy "company.com" fallback.
        /// </summary>
        string EmailDomain { get; }

        string AuthToken { get; }
        bool UseSsl { get; }
        bool ShowIssueStateInBranchTitle { get; }
        bool PostCommentsToTickets { get; }

        /// <summary>
        /// Issue state(s) to not display in branch title when ShowIssueStateInBranchTitle = true.
        /// </summary>
        /// <remarks>Use commas to separate multiple states.</remarks>
        string IgnoreIssueStateForBranchTitle { get; }

        string CreateBranchIssueQuery { get; }

        string CreateBranchTransitions { get; }

        ExtensionWorkingMode WorkingMode { get; }

        List<IssueTrackerConfigurationParameter> GetYouTrackParameters();

        string GetDecryptedPassword();
    }
}