using System;
using NUnit.Framework;
using PixelSoul.App.Session;
using PixelSoul.Core.Session;

namespace PixelSoul.Tests.EditMode
{
    public sealed class GameSessionIsolationTests
    {
        [Test]
        public void FailRun_WipesRiskBagAndSouls_PreservesPermanentGearAndSafeBox()
        {
            var profile = new PermanentProfileData { Gold = 250, PurifiedSouls = 40 };
            profile.SecondaryWeaponId = "weapon.greatsword";
            profile.UnlockedTalentIds.Add("talent.a");
            profile.Weapons.Add(new WeaponUpgradeRecord { WeaponId = "weapon.straight_sword", UpgradeLevel = 2 });

            var session = new GameSession(profile);
            ActiveRunState run = session.StartNewRun(startingFlasks: 3);
            run.BagItems.Add(new RelicInstance { InstanceGuid = "r1", ItemId = "relic.chalice", Weight = 30f, BaseValue = 120 });
            run.SafeBoxItem = new RelicInstance { InstanceGuid = "s1", ItemId = "relic.seal", Weight = 5f, BaseValue = 80 };
            run.UnpurifiedSouls = 999;

            session.FailRun();
            session.FailRun();
            run.SafeBoxItem.InstanceGuid = "modified";
            Assert.AreEqual(2, profile.DayIndex);
            Assert.AreEqual("weapon.straight_sword", profile.PrimaryWeaponId);
            Assert.AreEqual("weapon.greatsword", profile.SecondaryWeaponId);
            Assert.AreEqual("weapon.straight_sword", profile.Weapons[0].WeaponId);
            CollectionAssert.AreEqual(new[] { "talent.a" }, profile.UnlockedTalentIds);

            Assert.IsFalse(session.IsInRun);
            Assert.AreEqual(250, session.PermanentProfile.Gold);
            Assert.AreEqual(40, session.PermanentProfile.PurifiedSouls);
            Assert.AreEqual(1, session.PermanentProfile.Weapons.Count);
            Assert.AreEqual(2, session.PermanentProfile.Weapons[0].UpgradeLevel);
            Assert.AreEqual(1, session.PermanentProfile.CampStash.Count);
            Assert.AreEqual("s1", session.PermanentProfile.CampStash[0].InstanceGuid);
        }

        [Test]
        public void CompleteExtraction_AtomicallyCommitsBagAndSoulsToPermanentProfile()
        {
            var session = new GameSession(new PermanentProfileData { PurifiedSouls = 10 });
            ActiveRunState run = session.StartNewRun();
            run.BagItems.Add(new RelicInstance { InstanceGuid = "r1", ItemId = "relic.chalice", Weight = 25f, BaseValue = 100 });
            run.BagItems.Add(new RelicInstance { InstanceGuid = "r2", ItemId = "relic.ore", Weight = 40f, BaseValue = 150 });
            run.UnpurifiedSouls = 120;

            run.SafeBoxItem = new RelicInstance { InstanceGuid = "safe", BaseValue = 75 };
            session.CompleteExtraction();
            session.CompleteExtraction();
            run.BagItems[0].BaseValue = run.SafeBoxItem.BaseValue = -1;
            Assert.AreEqual(100, session.PermanentProfile.CampStash[0].BaseValue);
            Assert.AreEqual(75, session.PermanentProfile.CampStash[2].BaseValue);

            Assert.IsFalse(session.IsInRun);
            Assert.AreEqual(130, session.PermanentProfile.PurifiedSouls);
            Assert.AreEqual(3, session.PermanentProfile.CampStash.Count);
            Assert.AreEqual(2, session.PermanentProfile.DayIndex);
        }

        [Test]
        public void DescendDeeper_DoublesValueMultiplierWithoutRefillingFlasks()
        {
            var session = new GameSession();
            ActiveRunState run = session.StartNewRun(startingFlasks: 3);
            run.RemainingFlasks = 1;

            session.DescendDeeper();

            Assert.AreEqual(2, run.CurrentDepth);
            Assert.AreEqual(2f, run.ValueMultiplier, 0.0001f);
            Assert.AreEqual(1, run.RemainingFlasks);
        }

        [Test]
        public void StartNewRun_RejectsUnsettledRun()
        {
            var session = new GameSession();
            var run = session.StartNewRun();
            Assert.Throws<InvalidOperationException>(() => session.StartNewRun());
            Assert.AreSame(run, session.ActiveRun);
        }

        [TestCase("same")]
        [TestCase("duplicate")]
        [TestCase("stash")]
        [TestCase("blank")]
        [TestCase("negative")]
        [TestCase("overflow")]
        [TestCase("day")]
        [TestCase("deathDuplicate")]
        [TestCase("deathOverflow")]
        public void InvalidSettlement_LeavesProfileAndRunUntouched(string scenario)
        {
            var session = new GameSession();
            var profile = session.PermanentProfile;
            int day = scenario == "day" || scenario == "deathOverflow" ? int.MaxValue : 5;
            profile.DayIndex = day;
            profile.Gold = 12;
            profile.PurifiedSouls = 10;
            var existing = new RelicInstance { InstanceGuid = "old" };
            profile.CampStash.Add(existing);
            var run = session.StartNewRun();
            var first = new RelicInstance { InstanceGuid = "new" };
            run.BagItems.Add(first);
            run.UnpurifiedSouls = 20;
            run.SafeBoxItem = new RelicInstance { InstanceGuid = "safe" };
            switch (scenario)
            {
                case "same": run.SafeBoxItem = first; break;
                case "duplicate": run.BagItems.Add(first.Clone()); break;
                case "deathDuplicate":
                case "stash": run.SafeBoxItem = existing.Clone(); break;
                case "blank": run.SafeBoxItem.InstanceGuid = " "; break;
                case "negative": run.UnpurifiedSouls = -1; break;
                case "overflow": run.UnpurifiedSouls = int.MaxValue; break;
            }

            if (scenario.StartsWith("death"))
                Assert.Throws<InvalidOperationException>(session.FailRun);
            else
                Assert.Throws<InvalidOperationException>(session.CompleteExtraction);
            Assert.AreSame(run, session.ActiveRun);
            CollectionAssert.AreEqual(new[] { existing }, profile.CampStash);
            Assert.AreEqual(10, profile.PurifiedSouls);
            Assert.AreEqual(day, profile.DayIndex);
            Assert.AreEqual(12, profile.Gold);
            Assert.AreEqual("weapon.straight_sword", profile.PrimaryWeaponId);
            Assert.AreEqual(string.Empty, profile.SecondaryWeaponId);
            Assert.IsEmpty(profile.Weapons);
            Assert.IsEmpty(profile.UnlockedTalentIds);
        }
    }
}
