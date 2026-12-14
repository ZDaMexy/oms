// Copyright (c) OMS contributors. Licensed under the MIT Licence.

using NUnit.Framework;
using oms.Input;
using oms.Input.Devices;

namespace osu.Game.Rulesets.Bms.Tests
{
    [TestFixture]
    public class OmsHidAxisPerformanceTest
    {
        [Test]
        public void TestRepeatedAxisDirectionChangesDoNotAllocateAfterWarmup()
        {
            int presses = 0;
            int releases = 0;
            var handler = new OmsHidAxisInputHandler(new[]
            {
                new OmsBinding(OmsAction.Key1P_Scratch,
                    OmsBindingTrigger.HidAxis("turntable", 0, OmsAxisDirection.Positive),
                    OmsBindingTrigger.HidAxis("turntable", 0, OmsAxisDirection.Negative)),
            }, _ => presses++, _ => releases++);

            for (int i = 0; i < 256; i++)
                poll();
            presses = releases = 0;

            const int polls = 16384;
            var (allocated, elapsed) = InputPerformance.Measure(polls, _ => poll());

            TestContext.Progress.WriteLine($"hid-axis: polls={polls} transitions={presses + releases} allocated={allocated} elapsedMs={elapsed:F3}");
            Assert.Multiple(() =>
            {
                Assert.That(presses, Is.EqualTo(polls * 2));
                Assert.That(releases, Is.EqualTo(polls * 2));
                Assert.That(allocated, Is.Zero);
            });

            void poll()
            {
                handler.ApplyAxisDelta("turntable", 0, 5);
                handler.ApplyAxisDelta("turntable", 0, -5);
                handler.FinishPolling();
            }
        }

        [Test]
        public void TestCircularAndHeldStickMotionDoNotAllocateAfterWarmup()
        {
            int motions = 0;
            double time = 0;
            int position = 0;
            var handler = new OmsHidAxisInputHandler(new[]
            {
                new OmsBinding(OmsAction.Key1P_Scratch,
                    OmsBindingTrigger.HidAxis("turntable", 0, OmsAxisDirection.Positive,
                        axisSettings: new OmsAxisSettings(OmsAxisMode.CircularPosition))),
                new OmsBinding(OmsAction.Key2P_Scratch,
                    OmsBindingTrigger.HidAxis("stick", 0, OmsAxisDirection.Positive,
                        axisSettings: new OmsAxisSettings(OmsAxisMode.StickToMotion))),
            }, _ => { }, _ => { }, _ => motions++);
            handler.Update(time);
            handler.ApplyAxisChange(new OmsHidAxisChange("stick", 0, 100, 100, -100, 100, false));
            handler.ApplyAxisChange(new OmsHidAxisChange("turntable", 0, 0, position, 0, 255, false));

            for (int i = 0; i < 256; i++)
                poll();
            motions = 0;

            const int polls = 16384;
            var (allocated, elapsed) = InputPerformance.Measure(polls, _ => poll());

            TestContext.WriteLine($"hid-position-motion: polls={polls} motions={motions} allocated={allocated} elapsedMs={elapsed:F3}");
            Assert.That(motions, Is.EqualTo(polls * 2));
            Assert.That(allocated, Is.Zero);

            void poll()
            {
                handler.Update(time += 1);
                position = (position + 5) & 255;
                handler.ApplyAxisChange(new OmsHidAxisChange("turntable", 0, 5, position, 0, 255, false));
                handler.FinishPolling();
            }
        }
    }
}
