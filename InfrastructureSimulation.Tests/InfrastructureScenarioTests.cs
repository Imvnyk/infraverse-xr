using System;
using System.Linq;
using Xunit;
using InfraVerseXR.Core;
using InfraVerseXR.Missions;

namespace InfrastructureSimulation.Tests
{
    public class InfrastructureScenarioTests
    {
        [Fact]
        public void MissionStartsCorrectly()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();

            Assert.Equal(
                MissionState.IncidentDetected,
                scenario.State
            );
        }

        [Fact]
        public void DatabaseFailureAffectsDependencies()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();

            var servers = scenario.GetServers();

            Assert.Equal(
                ServerState.Offline,
                servers.Single(s => s.Id == "DB").State
            );

            Assert.Equal(
                ServerState.Degraded,
                servers.Single(s => s.Id == "API").State
            );

            Assert.Equal(
                ServerState.Degraded,
                servers.Single(s => s.Id == "WEB").State
            );

            Assert.Equal(
                ServerState.Running,
                servers.Single(s => s.Id == "BACKUP").State
            );

            Assert.Equal(3, scenario.Metrics.AffectedServices);
        }

        [Fact]
        public void IncorrectDiagnosisIsCounted()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();

            Assert.False(scenario.Diagnose("WEB"));
            Assert.Equal(1, scenario.ErrorCount);
        }

        [Fact]
        public void CorrectDiagnosisAllowsRecovery()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();

            Assert.True(scenario.Diagnose("DB"));

            Assert.Equal(
                MissionState.Recovering,
                scenario.State
            );
        }

        [Fact]
        public void RecoveryBeforeDiagnosisIsRefused()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();

            Assert.False(scenario.Recover());
        }

        [Fact]
        public void SuccessfulRecoveryRestoresAllServers()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();
            scenario.Diagnose("DB");

            Assert.True(scenario.Recover());

            Assert.Equal(
                MissionState.Completed,
                scenario.State
            );

            Assert.All(
                scenario.GetServers(),
                server =>
                {
                    Assert.Equal(
                        ServerState.Running,
                        server.State
                    );

                    Assert.True(server.IsConnected);
                }
            );
        }

        [Fact]
        public void PerfectInterventionProducesSuccess()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();
            scenario.Diagnose("DB");
            scenario.Recover();

            var report = scenario.BuildReport();

            Assert.Equal("Success", report.result);
            Assert.Equal(0, report.metrics.errors);
        }

        [Fact]
        public void InterventionWithErrorsProducesPartialSuccess()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();
            scenario.Diagnose("API");
            scenario.Diagnose("DB");
            scenario.Recover();

            var report = scenario.BuildReport();

            Assert.Equal("PartialSuccess", report.result);
            Assert.Equal(1, report.metrics.errors);
        }

        [Fact]
        public void ReportContainsServersAndEvents()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();
            scenario.Diagnose("DB");
            scenario.Recover();

            var report = scenario.BuildReport();

            Assert.Equal(4, report.servers.Count);
            Assert.NotEmpty(report.events);
            Assert.False(
                string.IsNullOrWhiteSpace(report.sessionId)
            );
        }

        [Fact]
        public void ReportKeepsSameSessionId()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();
            scenario.Diagnose("DB");
            scenario.Recover();

            var first = scenario.BuildReport();
            var second = scenario.BuildReport();

            Assert.Equal(
                first.sessionId,
                second.sessionId
            );
        }

        [Fact]
        public void ReportCannotBeBuiltBeforeCompletion()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();

            Assert.Throws<InvalidOperationException>(
                () => scenario.BuildReport()
            );
        }

        [Fact]
        public void CompletedMissionRejectsFurtherActions()
        {
            var scenario = new InfrastructureScenario();

            scenario.Start();
            scenario.Diagnose("DB");
            scenario.Recover();

            Assert.False(scenario.Diagnose("WEB"));
            Assert.False(scenario.Recover());
        }
    }
}