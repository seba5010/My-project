#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Discovery;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_SECRET_RECIPES_004")]
    public class SecretRecipeEditModeTests
    {
        [Test] public void NivelInsuficiente_NoEntrega()
        {
            Assert.IsFalse(SecretRecipeGate.CanCollect(10,"","",0,false,9,19,4,true,0,12,out string reason));
            StringAssert.Contains("nivel 10",reason);
        }
        [Test] public void MisionRequerida_NoSeOmitenRequisitos()
        {
            Assert.IsFalse(SecretRecipeGate.CanCollect(0,"quest_elena_03","",0,false,9,19,11,false,0,12,out _));
            Assert.IsTrue(SecretRecipeGate.CanCollect(0,"quest_elena_03","",0,false,9,19,11,true,0,12,out _));
        }
        [Test] public void Amistad_Requerida()
        {
            Assert.IsFalse(SecretRecipeGate.CanCollect(0,"","elena",3,false,9,19,11,true,2,12,out _));
            Assert.IsTrue(SecretRecipeGate.CanCollect(0,"","elena",3,false,9,19,11,true,3,12,out _));
        }
        [Test] public void HorariosQueCruzanMedianoche()
        {
            Assert.IsTrue(SecretRecipeGate.CanCollect(0,"","",0,true,20,5,11,true,0,23,out _));
            Assert.IsTrue(SecretRecipeGate.CanCollect(0,"","",0,true,20,5,11,true,0,3,out _));
            Assert.IsFalse(SecretRecipeGate.CanCollect(0,"","",0,true,20,5,11,true,0,12,out _));
        }
    }
}
#endif
