using NUnit.Framework;
using PixelSoul.Core;

namespace PixelSoul.Tests.PlayMode
{
    public sealed class PlayModeAssemblySmokeTest
    {
        [Test]
        public void RuntimeAssemblies_LoadWithExpectedConstants()
        {
            Assert.AreEqual(32, PixelConstants.PixelsPerUnit);
        }
    }
}
