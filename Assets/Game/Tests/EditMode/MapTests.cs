using System.Collections.Generic;
using UnityEngine;
using DreamDuelArena.Editor;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Presentation;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>Map identity: the catalog, the collision fingerprint and the menu's map choice.</summary>
    public sealed class MapTests
    {
        [Test]
        public void TheFingerprintIgnoresOrderAndFloatNoise()
        {
            Bounds[] boxes = { Box(0f, 1f), Box(5f, 2f), Box(-3f, 1f) };
            Bounds[] shuffled = { Box(5f, 2f), Box(-3f, 1f), Box(0.00001f, 1f) };

            uint first = MapHashSystem.Hash("spike", boxes, boxes.Length);
            uint second = MapHashSystem.Hash("spike", shuffled, shuffled.Length);

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void MovedGeometryOrAnotherMapChangesTheFingerprint()
        {
            Bounds[] boxes = { Box(0f, 1f), Box(5f, 2f) };
            Bounds[] moved = { Box(0f, 1f), Box(5.01f, 2f) };

            uint original = MapHashSystem.Hash("spike", (Bounds[])boxes.Clone(), boxes.Length);

            Assert.That(MapHashSystem.Hash("spike", moved, moved.Length), Is.Not.EqualTo(original));
            Assert.That(MapHashSystem.Hash("flat", boxes, boxes.Length), Is.Not.EqualTo(original));
        }

        [Test]
        public void TheCatalogStartsWithTheRingAndCyclesThroughEveryMap()
        {
            MapCatalog catalog = MapTools.LoadOrCreateCatalog();
            List<string> seen = new List<string>();
            string id = catalog.Default.Id;

            for (int i = 0; i < catalog.Maps.Count; i++)
            {
                seen.Add(id);
                id = catalog.Next(id).Id;
            }

            Assert.That(catalog.Maps.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(seen, Is.Unique);
            Assert.That(id, Is.EqualTo(catalog.Default.Id));
            Assert.That(catalog.Default.Id, Is.EqualTo(MapTools.RingId));
            Assert.That(catalog.TryFind(MapTools.CanyonsId, out MapDefinition canyons), Is.True);
            Assert.That(canyons.SceneAddress, Is.EqualTo("MapCanyons"));
            Assert.That(catalog.TryFind("nowhere", out MapDefinition _), Is.False);
        }

        [Test]
        public void TheMenuNamesTheChosenMap()
        {
            Assert.That(MenuSystem.MapText("Полигон"), Is.EqualTo("Карта: Полигон"));
            Assert.That(MenuSystem.MapText(null), Is.EqualTo("Карта: нет карт"));
        }

        private static Bounds Box(float x, float size) =>
            new Bounds(new Vector3(x, 0f, 0f), new Vector3(size, size, size));
    }
}
