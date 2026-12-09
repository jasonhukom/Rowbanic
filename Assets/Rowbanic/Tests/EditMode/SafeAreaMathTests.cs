using NUnit.Framework;
using Rowbanic.UI;
using UnityEngine;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class SafeAreaMathTests
    {
        [Test]
        public void ComputeNormalizedAnchors_HandlesNotchedMobileResolution()
        {
            Rect safeArea = new Rect(120f, 40f, 2160f, 1000f);
            SafeAreaMath.ComputeNormalizedAnchors(safeArea, 2400, 1080, out Vector2 min, out Vector2 max);

            Assert.AreEqual(0.05f, min.x, 0.0001f);
            Assert.AreEqual(40f / 1080f, min.y, 0.0001f);
            Assert.AreEqual(2280f / 2400f, max.x, 0.0001f);
            Assert.AreEqual(1040f / 1080f, max.y, 0.0001f);
        }

        [Test]
        public void ComputeNormalizedAnchors_HandlesInvalidScreenDimensionsSafely()
        {
            SafeAreaMath.ComputeNormalizedAnchors(new Rect(0, 0, 100, 100), 0, 0, out Vector2 min, out Vector2 max);

            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);
        }
    }
}
