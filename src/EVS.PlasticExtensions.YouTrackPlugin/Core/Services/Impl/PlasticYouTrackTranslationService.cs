using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Codice.Client.IssueTracker;
using EVS.PlasticExtensions.YouTrackPlugin.Core.Models;
using log4net;
using YouTrackSharp.Issues;

namespace EVS.PlasticExtensions.YouTrackPlugin.Core.Services.Impl
{
    public class PlasticYouTrackTranslationService : IPlasticYouTrackTranslationService
    {
        private static readonly ILog _log = LogManager.GetLogger("extensions");

        // Candidate field names tried (in order) when resolving the assignee field on an issue.
        // The YouTrack API returns custom fields under their display name, which is localized on
        // non-English instances (e.g. "Responsables" in French), so the configured name comes first.
        private static readonly string[] AssigneeFieldNameFallbacks = { "Assignees", "Assignee" };

        private readonly string _assigneeFieldName;
        private readonly string _emailDomain;
        private readonly string _ignoreIssueStateForBranchTitle;
        private readonly bool _showIssueStateInBranchTitle;
        private readonly Dictionary<string, string> _stateTransitions;
        private readonly Dictionary<string, string> _usernameMapping;

        public PlasticYouTrackTranslationService(IYouTrackExtensionConfigFacade pConfig)
        {
            _usernameMapping = convertStringListToKVPDictionary(pConfig.UsernameMapping);
            _stateTransitions = convertStringListToKVPDictionary(pConfig.CreateBranchTransitions);
            _showIssueStateInBranchTitle = pConfig.ShowIssueStateInBranchTitle;
            _ignoreIssueStateForBranchTitle = pConfig.IgnoreIssueStateForBranchTitle;
            _assigneeFieldName = string.IsNullOrWhiteSpace(pConfig.AssigneeFieldName)
                ? AssigneeFieldNameFallbacks[0]
                : pConfig.AssigneeFieldName.Trim();
            _emailDomain = string.IsNullOrWhiteSpace(pConfig.EmailDomain)
                ? "company.com" //legacy fallback when "Email domain" is not configured
                : pConfig.EmailDomain.Trim();
        }

        public PlasticTask GetPlasticTaskFromIssue(Issue pIssue)
        {
            if (pIssue == null)
                throw new ArgumentNullException("pIssue");

            if (string.IsNullOrEmpty(pIssue.Id) || string.IsNullOrEmpty(pIssue.Summary))
            {
                _log.WarnFormat("The youtrack issue returned a null ID or Summary field.");
                return new PlasticTask() { CanBeLinked = false };
            }

            var result = new PlasticTask();
            result.Id = pIssue.Id;
            var title = pIssue.Summary;

            if (doesPropertyExist(pIssue, "State"))
            {
                var state = pIssue.GetField("state").AsCollection().Single();
                result.Title = getBranchTitle(state, title);
                result.Status = state;
            }
            else
            {
                result.Title = title;
                result.Status = "Unknown";
            }

            // The assignee column always shows the raw YouTrack login. Username Mapping is only
            // used in the other direction (UVCS user -> YouTrack login) to filter "my tasks".
            var assignee = GetAssigneeFromYouTrackIssue(pIssue, _assigneeFieldName);
            result.Owner = string.Equals(assignee.Username, "Unassigned", StringComparison.InvariantCultureIgnoreCase)
                ? string.Empty
                : assignee.Username;

            if (doesPropertyExist(pIssue, "Description"))
                result.Description = pIssue.GetField("description").AsString();

            result.CanBeLinked = true;
            return result;
        }

        /// <summary>
        ///     This method will take the mapping setting and allow mapping different authentication methods' usernames to issue
        ///     username.
        /// </summary>
        /// <param name="pAssignee">The username specified for configuration value UserId</param>
        /// <returns>the username to pass to youtrack to filter for issues assignee.</returns>
        public string GetYouTrackUsernameFromPlasticUsername(string pAssignee)
        {
            if (string.IsNullOrEmpty(pAssignee))
                return string.Empty;

            if (_usernameMapping.TryGetValue(pAssignee, out var value))
                return value;

            // Tolerate email-style user ids: fall back to the local part.
            var atIndex = pAssignee.IndexOf('@');
            var localPart = atIndex > 0 ? pAssignee.Substring(0, atIndex) : pAssignee;

            if (!localPart.Equals(pAssignee, StringComparison.Ordinal) &&
                _usernameMapping.TryGetValue(localPart, out var mappedLocalPart))
                return mappedLocalPart;

            return localPart;
        }

        /// <summary>
        ///     Builds the YouTrack query fragment filtering issues by assignee, e.g. "{Assignees}: jdoe ".
        ///     Uses the configured assignee field name instead of the "for:" keyword, because the field
        ///     display name is localized on non-English instances. Returns an empty string when no
        ///     assignee is given.
        /// </summary>
        public string GetAssigneeSearchFilter(string pPlasticUsername)
        {
            var youTrackUsername = GetYouTrackUsernameFromPlasticUsername(pPlasticUsername);
            if (string.IsNullOrWhiteSpace(youTrackUsername))
                return string.Empty;

            return $"{{{_assigneeFieldName}}}: {youTrackUsername} ";
        }

        public string GetPlasticUsernameFromYouTrackUser(string pYouTrackUsername)
        {
            if (string.IsNullOrEmpty(pYouTrackUsername))
                return string.Empty;

            var value = _usernameMapping.ContainsValue(pYouTrackUsername)
                ? _usernameMapping.Single(kv =>
                    kv.Value.Equals(pYouTrackUsername, StringComparison.InvariantCultureIgnoreCase)).Key
                : pYouTrackUsername;

            return value;
        }

        public string GetPlasticUsernameFromYouTrackUser(YoutrackUser pUser)
        {
            return pUser == null
                ? string.Empty
                : GetPlasticUsernameFromYouTrackUser(pUser.Username);
        }

        public YoutrackUser GetAssigneeFromYouTrackIssue(Issue pIssue)
        {
            return GetAssigneeFromYouTrackIssue(pIssue, _assigneeFieldName);
        }

        public YoutrackUser GetAssigneeFromYouTrackIssue(Issue pIssue, string pUserFieldName = "Assignee")
        {
            var fieldName = resolveExistingFieldName(pIssue, pUserFieldName);
            if (fieldName == null)
                return new YoutrackUser("Unassigned", "Unassigned", string.Empty);

            var field = pIssue.GetField(fieldName);
            var youtrackUser = extractFirstAssignee(field.Value);
            if (youtrackUser == null)
                return new YoutrackUser("Unassigned", "Unassigned", string.Empty);

            return new YoutrackUser(youtrackUser.UserName, youtrackUser.FullName,
                $"{youtrackUser.UserName}@{_emailDomain}");
        }

        public string GetPlasticUserFromYouTrackIssue(Issue pIssue, string pUserFieldName)
        {
            var fieldName = resolveExistingFieldName(pIssue, pUserFieldName);
            if (fieldName == null)
                return string.Empty;

            var youtrackUser = GetAssigneeFromYouTrackIssue(pIssue, fieldName);
            return GetPlasticUsernameFromYouTrackUser(youtrackUser);
        }

        public string GetMarkAsOpenTransitionFromIssue(Issue pIssue)
        {
            if (!doesPropertyExist(pIssue, "State"))
                return string.Empty;

            var issueCurrentState = pIssue.GetField("State").AsString();

            if (_stateTransitions.ContainsKey(issueCurrentState))
            {
                var transitionCommand = _stateTransitions[issueCurrentState];
                return transitionCommand;
            }

            return string.Empty;
        }

        #region Support Methods

        /// <summary>
        /// Returns the first candidate field name that actually exists on the issue, or null.
        /// Field lookup is case-insensitive (YouTrackSharp uses a case-insensitive field dictionary).
        /// </summary>
        private static string resolveExistingFieldName(Issue pIssue, string pUserFieldName)
        {
            var candidates = new List<string> { pUserFieldName };
            candidates.AddRange(AssigneeFieldNameFallbacks);

            foreach (var candidate in candidates)
            {
                if (!string.IsNullOrWhiteSpace(candidate) && doesPropertyExist(pIssue, candidate))
                    return candidate;
            }

            return null;
        }

        /// <summary>
        /// Extracts the first assignee from a field value, tolerating both a single user object
        /// and a list of users (YouTrackSharp maps user fields to List&lt;Assignee&gt;).
        /// </summary>
        private static Assignee extractFirstAssignee(object pFieldValue)
        {
            switch (pFieldValue)
            {
                case null:
                    return null;
                case Assignee single:
                    return single;
                case IEnumerable<Assignee> assignees:
                    return assignees.FirstOrDefault();
                default:
                    return null;
            }
        }

        private static Dictionary<string, string> convertStringListToKVPDictionary(string pCSVList)
        {
            if (string.IsNullOrEmpty(pCSVList))
                return new Dictionary<string, string>();

            var dictionary = pCSVList.Split(';')
                .Select
                (pMapping =>
                {
                    var strings = pMapping.Split(':');
                    return new KeyValuePair<string, string>
                    (strings[0], strings.Length > 2
                        ? pMapping.Replace($"{strings[0]}:",
                            string.Empty) //accounts for commands like "state:in progress"
                        : strings[1]); //works for verbs in statemachine workflows
                })
                .ToDictionary(p => p.Key, p => p.Value);
            return dictionary;
        }

        private string getBranchTitle(string pIssueState, string pIssueSummary)
        {
            //if feature is disabled, return ticket summary.
            if (!_showIssueStateInBranchTitle)
                return pIssueSummary;

            //if feature is enabled but no states are ignored, return default format.
            if (string.IsNullOrEmpty(_ignoreIssueStateForBranchTitle.Trim()))
                return $"{pIssueSummary} [{pIssueState}]";

            //otherwise, consider the ignore list.
            var ignoreStates = new ArrayList(_ignoreIssueStateForBranchTitle.Trim().Split(','));
            return ignoreStates.Contains(pIssueState)
                ? pIssueSummary
                : $"{pIssueSummary} [{pIssueState}]";
        }

        private static bool doesPropertyExist(Issue pIssue, string pPropertyName)
        {
            return pIssue.GetField(pPropertyName) != null;
        }

        #endregion
    }
}