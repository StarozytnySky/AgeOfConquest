using System.IO;
using Aoc.Editor;
using NUnit.Framework;

namespace Aoc.Tests
{
    public sealed class RepositoryVersionTests
    {
        /// <summary>Accept both historical versions and extended Classic release identifiers without truncation.</summary>
        [TestCase("0.1", "0.1")]
        [TestCase("0.1.5", "0.1.5")]
        [TestCase("0.6.7.16", "0.6.7.16")]
        [TestCase("0.6.7.16.1", "0.6.7.16.1")]
        [TestCase("0.6.7.10.11", "0.6.7.10.11")]
        [TestCase("0.6.7.16.1.2", "0.6.7.16.1.2")]
        [TestCase(" 0.6.7.16.1\r\n", "0.6.7.16.1")]
        public void PreservesReleaseIdentity(string text, string expected)
        {
            Assert.That(RepositoryVersion.Parse(text), Is.EqualTo(expected));
        }

        /// <summary>Reject missing components, negative numbers, suffixes, overflow and non-ASCII digits.</summary>
        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("1")]
        [TestCase("0..1")]
        [TestCase(".0.1")]
        [TestCase("0.1.")]
        [TestCase("0.-1")]
        [TestCase("0.+1")]
        [TestCase("0. 1")]
        [TestCase("0.1-preview")]
        [TestCase("0.2147483648")]
        [TestCase("0.١")]
        public void RejectsMalformedReleaseIdentity(string text)
        {
            Assert.Throws<InvalidDataException>(() => RepositoryVersion.Parse(text));
        }

        /// <summary>Match the player launcher's maximum manifest version length exactly.</summary>
        [Test]
        public void EnforcesManifestLengthLimit()
        {
            string valid = "10" + string.Concat(System.Linq.Enumerable.Repeat(".1", 31));
            Assert.That(valid.Length, Is.EqualTo(64));
            Assert.That(RepositoryVersion.Parse(valid), Is.EqualTo(valid));
            Assert.Throws<InvalidDataException>(() => RepositoryVersion.Parse(valid + "1"));
        }
    }
}
