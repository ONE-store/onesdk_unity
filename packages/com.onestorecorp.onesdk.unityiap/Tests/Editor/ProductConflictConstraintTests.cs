using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace OneStoreCorp.Sdk.Purchase.UnityIap.Tests
{
    /// <summary>
    /// Every assembly of this package switches off next to the ONE SDK package, so a new asmdef can't forget it. Only
    /// the install check stays on, to explain why.
    /// </summary>
    public class ProductConflictConstraintTests
    {
        const string Define = "ONESDK_PRODUCT_CONFLICT";
        const string OtherProduct = "com.onestorecorp.onesdk";
        const string InstallCheckAssembly = "OneStoreCorp.Sdk.UnityIap.InstallCheck.Editor";

        [Serializable]
        class Asmdef
        {
            public string name;
            public string[] references;
            public string[] defineConstraints;
            public VersionDefine[] versionDefines;
        }

        [Serializable]
        class VersionDefine
        {
            public string name;
            public string expression;
            public string define;
        }

        static Asmdef[] PackageAsmdefs()
        {
            string root = PackageInfo.FindForAssembly(typeof(ProductConflictConstraintTests).Assembly).resolvedPath;
            return Directory.GetFiles(root, "*.asmdef", SearchOption.AllDirectories)
                .Select(path => JsonUtility.FromJson<Asmdef>(File.ReadAllText(path)))
                .ToArray();
        }

        [Test]
        public void EveryAssemblyDefinesTheConflictWhenTheOtherProductIsInstalled()
        {
            foreach (var asmdef in PackageAsmdefs())
            {
                bool defines = asmdef.versionDefines.Any(v =>
                    v.name == OtherProduct && v.expression == "0.0.0" && v.define == Define);
                Assert.IsTrue(defines, $"{asmdef.name} needs the versionDefine {OtherProduct} → {Define}");
            }
        }

        [Test]
        public void EveryAssemblyButTheInstallCheckIsSwitchedOffByTheConflict()
        {
            var asmdefs = PackageAsmdefs();
            CollectionAssert.Contains(asmdefs.Select(a => a.name).ToArray(), InstallCheckAssembly);

            foreach (var asmdef in asmdefs)
            {
                bool constrained = asmdef.defineConstraints.Contains("!" + Define);
                if (asmdef.name == InstallCheckAssembly)
                {
                    Assert.IsFalse(constrained, "the install check has to compile when both products are installed");
                    CollectionAssert.IsEmpty(asmdef.references, "the install check can't lean on a switched-off assembly");
                }
                else
                {
                    Assert.IsTrue(constrained, $"{asmdef.name} needs the constraint !{Define}");
                }
            }
        }
    }
}
