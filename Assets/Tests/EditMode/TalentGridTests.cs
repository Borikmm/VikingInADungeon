using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace VikingInADungeon.Tests
{
    public sealed class TalentGridTests
    {
        private static readonly Type Grid = Type.GetType("TalentGrid, Assembly-CSharp", true);
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;

        [TestCase(148)]
        [TestCase(250)]
        [TestCase(352)]
        [TestCase(448)]
        public void CentersPreserveTheOldReadingOrderAndFitAboveTheStatusRows(int available)
        {
            for (int count = 1; count <= 20; count++)
            {
                var grid = Activator.CreateInstance(Grid, Instance, null, new object[] { count, (float)available }, null);
                float Value(string field) => (float)Grid.GetField(field, Instance).GetValue(grid);
                var center = Grid.GetMethod("Center", Instance);
                Vector2 Point(int index) => (Vector2)center.Invoke(grid, new object[] { index });
                float scale = Value("Scale");
                float height = Value("Height");
                Assert.Greater(scale, 0);
                Assert.LessOrEqual(height + 9, available);
                if (available == 448 && count == 20)
                {
                    Assert.AreEqual(318, height);
                }

                // Recreate the original square by appending its right column, then the last row.
                var old = new int[5, 5];
                int id = 0;
                for (int edge = 0; edge < 5; edge++)
                {
                    for (int row = 0; row < edge; row++) old[row, edge] = id++;
                    for (int col = 0; col <= edge; col++) old[edge, col] = id++;
                }
                var byPosition = Enumerable.Range(0, count).OrderBy(i => Point(i).y).ThenBy(i => Point(i).x);
                CollectionAssert.AreEqual(old.Cast<int>().Where(i => i < count), byPosition, "Reading order");
                foreach (var row in byPosition.Select(Point).GroupBy(cell => cell.y))
                {
                    Assert.AreEqual(156, row.Average(cell => cell.x), .001f, "Centered row");
                    foreach (var cell in row)
                    {
                        Assert.GreaterOrEqual(cell.y - 42 * scale, 62);
                        Assert.LessOrEqual(cell.y + 46 * scale, height - 16 + .001f);
                        Assert.GreaterOrEqual(cell.x - 42 * scale, 0);
                        Assert.LessOrEqual(cell.x + 47 * scale, 312);
                    }
                }
            }
        }
    }
}
