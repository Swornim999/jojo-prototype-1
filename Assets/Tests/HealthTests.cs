using NUnit.Framework;
using UnityEngine;

public class HealthTests
{
    GameObject go;
    Health health;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("TestFighter");
        health = go.AddComponent<Health>();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(go);
    }

    [Test]
    public void StartsAtFullHealth()
    {
        Assert.AreEqual(100, health.Current);
    }

    [Test]
    public void TakeDamageReducesHealth()
    {
        health.TakeDamage(30);
        Assert.AreEqual(70, health.Current);
    }

    [Test]
    public void HealthNeverGoesBelowZero()
    {
        health.TakeDamage(500);
        Assert.AreEqual(0, health.Current);
        Assert.IsTrue(health.IsDead);
    }

    [Test]
    public void ResetHealthRestoresFullHealth()
    {
        health.TakeDamage(60);
        health.ResetHealth();
        Assert.AreEqual(100, health.Current);
    }
}