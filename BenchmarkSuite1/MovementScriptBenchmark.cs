using BenchmarkDotNet.Attributes;
using UnityEngine;
using Microsoft.VSDiagnostics;

[SimpleJob(warmupCount: 3, targetCount: 5)]
[CPUUsageDiagnoser]
public class MovementScriptBenchmark
{
    private GameObject playerObject;
    private MovementScript movementScript;
    private Rigidbody rb;
    private Transform orientor;
    [GlobalSetup]
    public void Setup()
    {
        // Create a player GameObject with necessary components
        playerObject = new GameObject("Player");
        rb = playerObject.AddComponent<Rigidbody>();
        movementScript = playerObject.AddComponent<MovementScript>();
        // Create an orientor for direction
        GameObject orientorObject = new GameObject("Orientor");
        orientorObject.transform.parent = playerObject.transform;
        orientor = orientorObject.transform;
        // Set up the movement script
        movementScript.orientor = orientor;
        movementScript.speed = 10f;
        movementScript.boostSpeed = 20f;
        movementScript.jumpHeight = 1f;
        movementScript.gravity = 1f;
        movementScript.airControl = 0.5f;
        movementScript.drag = 0.1f;
        movementScript.staticFriction = 0.5f;
        movementScript.kineticFriction = 0.3f;
        movementScript.playerHeight = 2f;
        movementScript.speedCap = 15f;
        movementScript.boostCap = 25f;
        movementScript.masterSpeedCap = 30f;
        movementScript.groundMask = LayerMask.GetMask("Default");
        // Initialize the rigidbody
        rb.mass = 1f;
        rb.linearVelocity = new Vector3(5f, 0f, 5f);
    }

    [Benchmark]
    public void BenchmarkFixedUpdate()
    {
        // Simulate movement input
        movementScript.OnMove(new InputValue(new Vector2(1f, 1f)));
        movementScript.OnSprint(new InputValue(true));
        // Run the fixed update cycle
        movementScript.GetType().GetMethod("FixedUpdate", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(movementScript, null);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        Object.Destroy(playerObject);
    }
}