// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Game.Online.Chat;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class ExternalLinkOpenerTest
    {
        [TestCase("/news", null, null, false)]
        [TestCase("/news", "https://site.example", "https://site.example/news", true)]
        [TestCase("//other.example/news", "https://site.example", "https://other.example/news", false)]
        [TestCase("https://site.example@other.example/", "https://site.example", null, false)]
        [TestCase("https://other.example:8443/", null, null, false)]
        [TestCase("https://other.example/path", null, "https://other.example/path", false)]
        [TestCase("https://oms.example:8443/ir", null, "https://oms.example:8443/ir", true)]
        [TestCase("file:///C:/example", null, null, false)]
        public void TestParsedTarget(string input, string? website, string? expected, bool trusted)
        {
            var target = ExternalLinkOpener.ParseTarget(input, website, "https://oms.example:8443", out bool isTrusted);
            Assert.That(target?.AbsoluteUri, Is.EqualTo(expected));
            Assert.That(isTrusted, Is.EqualTo(trusted));
        }

        [TestCase("https://outside.example/", "", false)]
        [TestCase("https://outside.example/", null, false)]
        [TestCase("https://outside.example/", "invalid", false)]
        [TestCase("https://oms.zdamexy.work/ir", "https://oms.zdamexy.work", true)]
        [TestCase("https://OMS.ZDAMEXY.WORK:443/ir?x=1#chart", "https://oms.zdamexy.work/", true)]
        [TestCase("https://oms.zdamexy.work.evil.example/", "https://oms.zdamexy.work", false)]
        [TestCase("https://oms.zdamexy.work@evil.example/", "https://oms.zdamexy.work", false)]
        [TestCase("https://evil.example@oms.zdamexy.work/", "https://oms.zdamexy.work", false)]
        [TestCase("https://oms.zdamexy.work:8443/", "https://oms.zdamexy.work", false)]
        [TestCase("http://oms.zdamexy.work/", "https://oms.zdamexy.work", false)]
        [TestCase("https://sub.oms.zdamexy.work/", "https://oms.zdamexy.work", false)]
        [TestCase("file:///C:/test.txt", "file:///C:/", false)]
        [TestCase("/ir", "", false)]
        public void TestOnlyConfiguredHttpOriginIsTrusted(string url, string? origin, bool expected)
        {
            Assert.That(ExternalLinkOpener.IsTrustedOrigin(url, origin), Is.EqualTo(expected));
        }
    }
}
