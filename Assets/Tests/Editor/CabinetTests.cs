using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio.Tests
{
    public sealed class CabinetTests
    {
        [Test]
        public void BoardFollowsBothCabinetsAndAllBets()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/Lucky Trio.unity");
            try
            {
                var game = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<GameController>(true)).Single();
                var board = game.GetComponentInChildren<PayoutBoard>(true);
                var cabinets = game.GetComponentsInChildren<CabinetView>(true);
                Assert.AreEqual(2, cabinets.Length);
                foreach (var cabinet in cabinets)
                foreach (int bet in new[] { 10, 50, 100, 250, 500 })
                {
                    board.Refresh(cabinet, bet);
                    foreach (Symbol symbol in System.Enum.GetValues(typeof(Symbol)))
                    {
                        var row = board.transform.Find(symbol.ToString());
                        for (int i = 1; i <= 3; i++)
                            Assert.AreEqual(cabinet.ArtFor(symbol), row.Find("Match " + i).GetComponent<Image>().sprite);
                        var amount = row.Find("Award").GetComponent<Text>();
                        Assert.AreEqual((bet * Paytable.Multiplier(symbol)).ToString(), amount.text);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [TestCase("Midnight Premiere")]
        [TestCase("Classic")]
        public void OnlyWinsRaiseTheSignAndLights(string name)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + name + ".prefab");
            var root = Object.Instantiate(prefab);
            try
            {
                var lamps = root.GetComponent<CabinetLights>();
                var display = root.GetComponentInChildren<CelebrationGraphic>(true);
                var sign = root.transform.Find("Win sign").gameObject;
                Assert.AreEqual("Lucky Trio/Footlights", display.material.shader.name);
                Assert.IsNotNull(sign.GetComponent<Image>().sprite);
                lamps.Finish(false);
                Assert.IsFalse(sign.activeSelf || display.gameObject.activeSelf);
                lamps.Finish(true);
                Assert.IsTrue(sign.activeSelf && display.gameObject.activeSelf);
                lamps.EndShow();
                Assert.IsFalse(sign.activeSelf || display.gameObject.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
