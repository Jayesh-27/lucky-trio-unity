using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyTrio.Tests
{
    public sealed class ReelLandingTests
    {
        [TestCase("Theatre reel")]
        [TestCase("Classic reel")]
        public void EveryTransitionLandsOnTheCorrectSpriteAndPosition(string prefabName)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/" + prefabName + ".prefab");
            Assert.IsNotNull(prefab);
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<ReelView>();
                Assert.IsNotNull(instance.GetComponent<RectMask2D>());
                var cells = instance.GetComponentsInChildren<ReelGlyph>();
                Assert.AreEqual(5, cells.Length);
                var visible = cells[2];
                for (int index = 0; index < 3; index++)
                for (int origin = 0; origin < 4; origin++)
                for (int target = 0; target < 4; target++)
                {
                    view.Display(index, (Symbol)origin);
                    view.StartSpin((Symbol)target);
                    Assert.IsFalse(view.Stopped);
                    Assert.AreEqual((Symbol)origin, view.Center);
                    int impacts = 0;
                    // Irregular steps include a long frame and a late final callback.
                    foreach (float seconds in new[] { 0, .11f, .32f, .73f, 1.05f, 1.38f, 1.63f, 2.01f, 2.78f, 4.25f, 5.1f, 6f })
                        if (view.Advance(seconds)) impacts++;
                    Assert.IsTrue(view.Stopped);
                    Assert.AreEqual(1, impacts);
                    Assert.AreEqual((Symbol)target, view.Center);
                    string[] theatre = { "Seven", "Cherries", "Bell", "Bars" };
                    string sprite = prefabName == "Theatre reel" ? theatre[target] : "slot-symbol" + (target + 1);
                    Assert.AreEqual(sprite, visible.sprite.name);
                    Assert.AreEqual(Vector2.zero, visible.rectTransform.anchoredPosition);
                    Assert.AreEqual(visible.rectTransform.sizeDelta.x, visible.rectTransform.sizeDelta.y);
                    Assert.AreEqual(visible.rectTransform.rect.width, visible.rectTransform.rect.height);
                }
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
