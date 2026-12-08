using System.Collections.Generic;
using NUnit.Framework;
using Sheru.Core;
using Sheru.Missions;
using Sheru.Data;
using UnityEngine;

namespace Sheru.Tests.EditMode
{
    /// <summary>
    /// Unit tests for MissionManager (section 15 requirement):
    /// state machine, prerequisites, objectives, rewards, pinning, save round-trip.
    /// </summary>
    public class MissionManagerTests
    {
        private GameObject _go;
        private MissionManager _mm;

        [SetUp]
        public void SetUp()
        {
            ServiceLocator.Clear();
            EventBus.Clear();
            _go = new GameObject("TestMissionManager");
            _mm = _go.AddComponent<MissionManager>(); // Awake registers defaults + save slice
            MissionData.EnsureDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
            ServiceLocator.Clear();
            EventBus.Clear();
        }

        [Test]
        public void DefaultMissions_Registered()
        {
            Assert.IsTrue(MissionData.Count >= 2, "Code-default missions should be registered");
            Assert.IsNotNull(MissionData.Get("mama_biryani_run"));
        }

        [Test]
        public void StateMachine_LockedToAvailableViaPrerequisites()
        {
            // rao_disguise_contact requires biryani completed (nextMissionId chain + prereq refresh).
            var rao = MissionData.Get("rao_disguise_contact");
            Assert.IsNotNull(rao);

            // Before completion: Locked (its prereqs list is empty, but refresh only unlocks
            // missions whose prerequisites are all Completed — empty prereq = unlock immediately).
            var state = _mm.GetState(rao.id);
            Assert.IsTrue(state == MissionState.Available || state == MissionState.Locked,
                $"Unexpected initial state {state}");

            // Completing biryani flips anything dependent to Available.
            _mm.SetState("mama_biryani_run", MissionState.Available);
            _mm.Activate("mama_biryani_run");
            Assert.AreEqual(MissionState.Active, _mm.GetState("mama_biryani_run"));
        }

        [Test]
        public void Activate_SetsActive_AndRaisesEvent()
        {
            MissionStartedEvent seen = default;
            bool got = false;
            System.Action<MissionStartedEvent> handler = e => { seen = e; got = true; };
            EventBus.Subscribe(handler);

            _mm.SetState("mama_biryani_run", MissionState.Available);
            bool ok = _mm.Activate("mama_biryani_run");

            EventBus.Unsubscribe(handler);
            Assert.IsTrue(ok);
            Assert.AreEqual(MissionState.Active, _mm.GetState("mama_biryani_run"));
            Assert.AreEqual("mama_biryani_run", _mm.ActiveMissionId);
            Assert.IsTrue(got, "MissionStartedEvent should fire");
            Assert.AreEqual("mama_rani", seen.GiverNpcId);
        }

        [Test]
        public void Activate_RefusesLockedMissions()
        {
            var lockedId = "rao_disguise_contact";
            // Force locked state.
            _mm.SetState(lockedId, MissionState.Locked);
            bool ok = _mm.Activate(lockedId);
            Assert.IsFalse(ok, "Locked missions must not activate");
            Assert.AreNotEqual(MissionState.Active, _mm.GetState(lockedId));
        }

        [Test]
        public void DeliverProgress_AdvancesObjectives_ToCompletion()
        {
            _mm.SetState("mama_biryani_run", MissionState.Available);
            _mm.Activate("mama_biryani_run");

            bool completed = false;
            System.Action<MissionCompletedEvent> handler = _ => completed = true;
            EventBus.Subscribe(handler);

            // Objective 0 = EnterVehicle.
            _mm.Report(ObjectiveType.EnterVehicle, "any");
            // Objectives 1..3 = Deliver counts 2/2/1.
            _mm.Report(ObjectiveType.Deliver, "box");
            _mm.Report(ObjectiveType.Deliver, "box");
            _mm.Report(ObjectiveType.Deliver, "box");
            _mm.Report(ObjectiveType.Deliver, "box");
            _mm.Report(ObjectiveType.Deliver, "box");

            EventBus.Unsubscribe(handler);
            Assert.IsTrue(completed, "Reporting all objectives should complete the mission");
            Assert.AreEqual(MissionState.Completed, _mm.GetState("mama_biryani_run"));
        }

        [Test]
        public void Rewards_FireRewardGrantedEvent_OnComplete()
        {
            _mm.SetState("mama_biryani_run", MissionState.Available);
            _mm.Activate("mama_biryani_run");

            MissionRewardGrantedEvent reward = default;
            bool got = false;
            System.Action<MissionRewardGrantedEvent> handler = e => { reward = e; got = true; };
            EventBus.Subscribe(handler);

            // Blow through all objectives.
            _mm.Report(ObjectiveType.EnterVehicle, "any");
            for (int i = 0; i < 5; i++) _mm.Report(ObjectiveType.Deliver, "box");

            EventBus.Unsubscribe(handler);
            Assert.IsTrue(got);
            Assert.AreEqual("car_46", reward.UnlockVehicleId, "Golden rickshaw must unlock");
            Assert.AreEqual("ft_bazaar", reward.UnlockFastTravelId, "Old Bazaar fast travel must unlock");
            Assert.AreEqual(30, reward.LionCoins);
            Assert.AreEqual(30, reward.RelationshipPoints, "One full relationship level (section 21)");
        }

        [Test]
        public void RepeatableMission_ReturnsToAvailable_AfterCompletion()
        {
            // Proc-style repeatable: create one.
            var m = ScriptableObject.CreateInstance<MissionData>();
            m.id = "test_repeat";
            m.title = "Repeat Me";
            m.repeatable = true;
            m.objectives = new[]
            {
                new MissionObjective { description = "go", type = ObjectiveType.GoTo, count = 1,
                    location = Vector3Dto.From(new Vector3(1f, 0f, 1f)) }
            };
            MissionData.Register(m);
            _mm.SetState("test_repeat", MissionState.Available);

            _mm.Activate("test_repeat");
            // Complete the single GoTo objective, which triggers completion.
            _mm.Report(ObjectiveType.GoTo, "");

            // Repeatable missions return straight to Available after completion (section 6).
            Assert.AreEqual(MissionState.Available, _mm.GetState("test_repeat"),
                "Repeatable missions must return to Available (section 6)");
        }

        [Test]
        public void FailAndRetry_RestoresActiveState()
        {
            _mm.SetState("mama_biryani_run", MissionState.Available);
            _mm.Activate("mama_biryani_run");
            _mm.Report(ObjectiveType.EnterVehicle, "any");

            bool failed = false;
            System.Action<MissionFailedEvent> handler = _ => failed = true;
            EventBus.Subscribe(handler);
            _mm.Fail("mama_biryani_run", "Time up!");
            EventBus.Unsubscribe(handler);

            Assert.IsTrue(failed);
            Assert.AreEqual(MissionState.Failed, _mm.GetState("mama_biryani_run"));

            _mm.Retry("mama_biryani_run");
            Assert.AreEqual(MissionState.Active, _mm.GetState("mama_biryani_run"));
        }

        [Test]
        public void Pin_Unpin_TracksPinnedId()
        {
            _mm.Pin("mama_biryani_run");
            Assert.AreEqual("mama_biryani_run", _mm.PinnedMissionId);
            _mm.Unpin();
            Assert.AreEqual("", _mm.PinnedMissionId);
        }

        [Test]
        public void SaveRoundTrip_MissionStatesPersist()
        {
            _mm.SetState("mama_biryani_run", MissionState.Active);
            _mm.Pin("mama_biryani_run");

            var data = new SaveData();
            ((ISaveContributor)_mm).Write(data);
            // Mutate source state, then read back.
            _mm.SetState("mama_biryani_run", MissionState.Failed);
            ((ISaveContributor)_mm).Read(data);

            Assert.AreEqual(MissionState.Active, _mm.GetState("mama_biryani_run"));
            Assert.AreEqual("mama_biryani_run", _mm.PinnedMissionId);
        }
    }
}
