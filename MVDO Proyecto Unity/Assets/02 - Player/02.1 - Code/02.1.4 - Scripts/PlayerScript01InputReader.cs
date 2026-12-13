using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerScript06TrickInputReader : MonoBehaviour
{
    [Header("Input Variables")]
    public InputActionAsset playerInput;
    public float deadZone = 0.6f;
    public float releaseDelay = 0.35f;
    public float maxTimeBetweenDirections = 0.8f;
    private Vector2 currentStickValue;

    [Space] [Header("Directional Inputs")]
    public int currentStickDirection;
    public List<int> currentSequence = new List<int>();

    //360 detection
    private float circleMinimumRotation = 300f;
    private float circleMinimumRadius = 0.35f;
    private float circleClosureTolerance = 0.45f;
    private float circleRotation;
    private bool circleDetected;   

    public event Action<int> OnPatternDetected;
    public event Action OnCircleDetected;

    enum StickDirection
    {
        None = 0,
        Up = 1,
        UpRight = 2,
        Right = 3,
        DownRight = 4,
        Down = 5,
        DownLeft = 6,
        Left = 7,
        UpLeft = 8
    }

    InputAction trickAction;

    readonly List<int> buffer = new List<int>();
    readonly List<Vector2> trajectory = new List<Vector2>();

    int[][] patterns = new int[0][];
    int lastDirection;

    float lastMovementTime;
    float lastDirectionTime;

    bool recording;
    bool circleEventSent;

    public void SetPatterns(int[][] newPatterns)
    { patterns = newPatterns ?? new int[0][]; }

    void Awake()
    {
        if (playerInput == null) { enabled = false; return; }
        trickAction = playerInput.FindAction("Tricks", true);
    }

    void OnEnable()
    {
        if (trickAction == null) return;
        trickAction.Enable();
    }

    void OnDisable()
    { if (trickAction != null) trickAction.Disable(); }

    void Update()
    {
        if (trickAction == null) return;

        // Lectura continua: no depende de performed/canceled.
        ProcessStick(trickAction.ReadValue<Vector2>());

        if (!recording) return;

        // Mientras el stick esté inclinado, no finalizar.
        if (currentStickValue.magnitude > deadZone) return;

        // Esperar antes de evaluar la combinación.
        float endDelay = Mathf.Max(releaseDelay, maxTimeBetweenDirections);

        if (Time.time - lastMovementTime < endDelay) return;

        for (int i = 0; i < patterns.Length; i++)
        {
            if (MatchesPattern(buffer, patterns[i]))
            { OnPatternDetected?.Invoke(i); break;}
        }

        ResetSequence();
    }

    void ProcessStick(Vector2 stick)
    {
        currentStickValue = stick;

        // Neutral: conservar el buffer y la última dirección.
        if (stick.magnitude <= deadZone)
        { currentStickDirection = 0; return;}

        float now = Time.time;

        // Si se excede el tiempo entre movimientos, iniciar otra secuencia.
        if (recording && now - lastMovementTime > maxTimeBetweenDirections)
        { ResetSequence();}

        recording = true;
        lastMovementTime = now;

        Vector2 point = stick.normalized;
        trajectory.Add(point);

        float angle = Mathf.Atan2(stick.y, stick.x) * Mathf.Rad2Deg;

        if (angle < 0f) angle += 360f;

        int direction = GetDirection(angle);
        currentStickDirection = direction;

        if (direction != lastDirection)
        {
            // Evitar registrar repetidamente cambios por ruido.
            buffer.Add(direction);
            lastDirection = direction;
            lastDirectionTime = now;

            currentSequence.Clear();
            currentSequence.AddRange(buffer);
        }

        CheckCircle();
    }

    int GetDirection(float angle)
    {
        // Sectores de 45 grados:
        // 1 Arriba, 2 Arriba-derecha, 3 Derecha,
        // 4 Abajo-derecha, 5 Abajo, 6 Abajo-izquierda,
        // 7 Izquierda, 8 Arriba-izquierda.

        int sector = Mathf.RoundToInt(angle / 45f) % 8;

        switch (sector)
        {
            case 0: return (int)StickDirection.Right;
            case 1: return (int)StickDirection.UpRight;
            case 2: return (int)StickDirection.Up;
            case 3: return (int)StickDirection.UpLeft;
            case 4: return (int)StickDirection.Left;
            case 5: return (int)StickDirection.DownLeft;
            case 6: return (int)StickDirection.Down;
            default: return (int)StickDirection.DownRight;
        }
    }

    void CheckCircle()
    {
        if (trajectory.Count < 8 || circleEventSent) return;

        float rotation = 0f;
        float pathLength = 0f;

        for (int i = 1; i < trajectory.Count; i++)
        {
            Vector2 a = trajectory[i - 1];
            Vector2 b = trajectory[i];

            float angleA = Mathf.Atan2(a.y, a.x) * Mathf.Rad2Deg;
            float angleB = Mathf.Atan2(b.y, b.x) * Mathf.Rad2Deg;

            rotation += Mathf.DeltaAngle(angleA, angleB);
            pathLength += Vector2.Distance(a, b);
        }

        circleRotation = Mathf.Abs(rotation);

        Vector2 center = Vector2.zero;

        foreach (Vector2 point in trajectory) center += point;

        center /= trajectory.Count;

        float radius = 0f;

        foreach (Vector2 point in trajectory) radius += Vector2.Distance(point, center);

        radius /= trajectory.Count;

        float closure = Vector2.Distance(trajectory[0], trajectory[trajectory.Count - 1]);

        if (circleRotation >= circleMinimumRotation && radius >= circleMinimumRadius && closure <= circleClosureTolerance && pathLength >= radius * 3f)
        {
            circleDetected = true;
            circleEventSent = true;
            OnCircleDetected?.Invoke();
        }
    }

    void ResetSequence()
    {
        buffer.Clear();
        trajectory.Clear();
        currentSequence.Clear();

        lastDirection = 0;
        lastMovementTime = 0f;
        lastDirectionTime = 0f;

        recording = false;
        circleEventSent = false;
        circleDetected = false;
        circleRotation = 0f;
        currentStickDirection = 0;
    }

    bool MatchesPattern(List<int> sequence, int[] pattern)
    {
        if (pattern == null || sequence.Count != pattern.Length) return false;

        for (int i = 0; i < pattern.Length; i++)
        { if (sequence[i] != pattern[i]) return false; }

        return true;
    }
}