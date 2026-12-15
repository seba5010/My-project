#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Managers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// L3-07b: tope del multiplicador combinado de velocidad de cocina (milagro × Frenesí/temporada).
    /// </summary>
    [Category("VDC_L3_MIRACLES")]
    public class MiracleCapEditModeTests
    {
        [Test]
        public void CombinedCookSpeed_AboveCap_ClampsToMax()
        {
            Assert.AreEqual(1.6f, MiracleManager.MaxCombinedCookSpeed, 0.001f);
            float combined = 1.35f * 1.5f;
            Assert.AreEqual(1.6f, MiracleManager.ClampCombinedCookSpeed(combined), 0.001f);
        }

        [Test]
        public void CombinedCookSpeed_WithinRange_KeepsValue()
        {
            Assert.AreEqual(1.2f, MiracleManager.ClampCombinedCookSpeed(1.2f), 0.001f);
        }

        [Test]
        public void CombinedCookSpeed_BelowMinimum_ClampsToFloor()
        {
            Assert.AreEqual(0.1f, MiracleManager.ClampCombinedCookSpeed(0f), 0.001f);
        }
    }
}
#endif
