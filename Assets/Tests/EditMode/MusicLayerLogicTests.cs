using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using LaunchYourCar.Audio;

namespace LaunchYourCar.Tests.EditMode
{
    public class MusicLayerLogicTests
    {
        private const float Step = 0.1f;

        private static void Run(MusicLayerLogic logic, float seconds, float speed01, bool nitro = false, bool airborne = false)
        {
            int steps = Mathf.RoundToInt(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                logic.Tick(speed01, nitro, airborne, Step);
            }
        }

        [Test]
        public void Rhythm_OpensAtSpeedThreshold_AndLeadStaysClosed()
        {
            var logic = new MusicLayerLogic();

            Run(logic, 1f, MusicLayerLogic.RhythmSpeedThreshold - 0.01f);
            Assert.That(logic.RhythmOn, Is.False);

            Run(logic, Step, MusicLayerLogic.RhythmSpeedThreshold);
            Assert.That(logic.RhythmOn, Is.True);
            Assert.That(logic.LeadOn, Is.False);
        }

        [Test]
        public void Rhythm_ClosesOnlyAfterReleaseDelay_AndBriefDipsDoNotCloseIt()
        {
            var logic = new MusicLayerLogic();
            Run(logic, 0.5f, 0.8f);

            Run(logic, MusicLayerLogic.ReleaseDelaySeconds - 0.3f, 0.2f);
            Assert.That(logic.RhythmOn, Is.True, "still inside the release delay");

            Run(logic, Step, 0.8f);
            Run(logic, MusicLayerLogic.ReleaseDelaySeconds - 0.3f, 0.2f);
            Assert.That(logic.RhythmOn, Is.True, "the dip timer restarted when speed came back");

            Run(logic, 0.5f, 0.2f);
            Assert.That(logic.RhythmOn, Is.False);
        }

        [Test]
        public void Lead_OpensOnNitroOrAirborne_AndNitroAlsoOpensRhythm()
        {
            var logic = new MusicLayerLogic();

            Run(logic, Step, 0.1f, airborne: true);
            Assert.That(logic.LeadOn, Is.True);
            Assert.That(logic.RhythmOn, Is.False, "being airborne alone does not open Rhythm");

            logic.Reset();
            Run(logic, Step, 0.1f, nitro: true);
            Assert.That(logic.LeadOn, Is.True);
            Assert.That(logic.RhythmOn, Is.True);

            Run(logic, MusicLayerLogic.ReleaseDelaySeconds + 0.2f, 0.1f);
            Assert.That(logic.LeadOn, Is.False);
            Assert.That(logic.RhythmOn, Is.False);
        }

        [Test]
        public void AudioCatalog_EveryZoneHasThreeEqualLengthMusicStems()
        {
            const string catalogPath = "Assets/ScriptableObjects/Configs/AudioEventCatalog.asset";
            AudioEventCatalogSO catalog = AssetDatabase.LoadAssetAtPath<AudioEventCatalogSO>(catalogPath);
            Assert.That(catalog, Is.Not.Null, catalogPath);

            foreach (string zone in new[] { "meadow", "desert", "snow" })
            {
                AudioClip baseClip = SingleClip(catalog, $"mus.zone.{zone}");
                foreach (string suffix in new[] { ".l2", ".l3" })
                {
                    AudioClip layer = SingleClip(catalog, $"mus.zone.{zone}{suffix}");
                    Assert.That(layer, Is.Not.SameAs(baseClip));
                    Assert.That(layer.samples, Is.EqualTo(baseClip.samples), $"{zone}{suffix} must match the base stem length to stay in sync");
                    Assert.That(layer.frequency, Is.EqualTo(baseClip.frequency));
                }
            }
        }

        private static AudioClip SingleClip(AudioEventCatalogSO catalog, string eventId)
        {
            AudioEventEntry entry = catalog.FindById(eventId);
            Assert.That(entry, Is.Not.Null, eventId);
            Assert.That(entry.clips, Has.Length.EqualTo(1), eventId);
            Assert.That(entry.clips[0], Is.Not.Null, eventId);
            return entry.clips[0];
        }
    }
}
