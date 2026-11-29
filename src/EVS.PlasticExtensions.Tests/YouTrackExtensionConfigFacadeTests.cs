using Codice.Client.IssueTracker;
using EVS.PlasticExtensions.YouTrackPlugin.Core.Models;
using EVS.PlasticExtensions.YouTrackPlugin.Core.Services.Impl;
using NUnit.Framework;

namespace EVS.PlasticExtensions.Tests
{
    [TestFixture]
    public class YouTrackExtensionConfigFacadeTests
    {
        [Test]
        public void ExplicitlyEmptyBranchPrefix_IsPreserved()
        {
            var config = new IssueTrackerConfiguration
            {
                Parameters = new[]
                {
                    new IssueTrackerConfigurationParameter
                    {
                        Name = ConfigParameterNames.BranchPrefix,
                        Value = string.Empty,
                        Type = IssueTrackerConfigurationParameterType.BranchPrefix,
                        IsGlobal = true
                    }
                }
            };

            var facade = new YouTrackExtensionConfigFacade(config);

            Assert.That(facade.BranchPrefix, Is.Empty);
        }

        [Test]
        public void EmptyWebGuiUrl_IsOptionalAndReturnedEmptyForSettings()
        {
            var config = new IssueTrackerConfiguration
            {
                Parameters = new[]
                {
                    new IssueTrackerConfigurationParameter
                    {
                        Name = ConfigParameterNames.WebGuiRootUrl,
                        Value = string.Empty,
                        Type = IssueTrackerConfigurationParameterType.Text,
                        IsGlobal = true
                    }
                }
            };

            var facade = new YouTrackExtensionConfigFacade(config);
            var webGuiParameter = facade.GetYouTrackParameters()
                .Find(parameter => parameter.Name == ConfigParameterNames.WebGuiRootUrl);

            Assert.That(facade.WebGuiRootUrl, Is.Null);
            Assert.That(webGuiParameter.Value, Is.Empty);
        }

        [Test]
        public void AssigneeFieldName_DefaultsToAssignees_WhenNotConfigured()
        {
            var facade = new YouTrackExtensionConfigFacade(new IssueTrackerConfiguration
            {
                Parameters = new IssueTrackerConfigurationParameter[0]
            });

            Assert.That(facade.AssigneeFieldName, Is.EqualTo("Assignees"));
            var parameter = facade.GetYouTrackParameters()
                .Find(p => p.Name == ConfigParameterNames.AssigneeFieldName);
            Assert.That(parameter, Is.Not.Null);
            Assert.That(parameter.Value, Is.EqualTo("Assignees"));
        }

        [Test]
        public void AssigneeFieldName_UsesConfiguredValue()
        {
            var facade = new YouTrackExtensionConfigFacade(new IssueTrackerConfiguration
            {
                Parameters = new[]
                {
                    new IssueTrackerConfigurationParameter
                    {
                        Name = ConfigParameterNames.AssigneeFieldName,
                        Value = "Localized Assignee Name",
                        Type = IssueTrackerConfigurationParameterType.Text,
                        IsGlobal = true
                    }
                }
            });

            Assert.That(facade.AssigneeFieldName, Is.EqualTo("Localized Assignee Name"));
        }

        [Test]
        public void EmailDomain_DefaultsToEmpty_WhenNotConfigured()
        {
            var facade = new YouTrackExtensionConfigFacade(new IssueTrackerConfiguration
            {
                Parameters = new IssueTrackerConfigurationParameter[0]
            });

            Assert.That(facade.EmailDomain, Is.Empty);
        }

        [Test]
        public void UsernameMapping_DefaultsToEmpty_WhenNotConfigured()
        {
            var facade = new YouTrackExtensionConfigFacade(new IssueTrackerConfiguration
            {
                Parameters = new IssueTrackerConfigurationParameter[0]
            });

            Assert.That(facade.UsernameMapping, Is.Empty);
        }
    }
}
