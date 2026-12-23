using UnityEngine;
using System.IO;

[System.Serializable]
public class PlayerSaveData
{
    public float posX;
    public float posY;
    public float posZ;

    public float rotY;

    public bool isCrouching;
}
[RequireComponent(typeof(CharacterController))]
public class PlayerMovment : MonoBehaviour
{
    // --------------------- REFERENCES ---------------------
    [Header("References")]
    public Camera playerCamera;
    public CharacterController cc;
    public СтопДляИнвентаря инвентарь;

    [Header("Modules")]
    public ИгрокДополнения игрок;
    public ИгрокКамера камера;
    public ИгрокФов фов;
    public ИгрокПриземление приземление;
    public ИгрокНаправленияСторон сторон;

    // --------------------- MOVEMENT ------------------------
    [Header("Movement")]
    public float walkSpeed = 6f;
    public float runSpeed = 12f;
    public float crouchSpeed = 3f;
    public float jumpPower = 7f;
    public float gravity = 10f;

    public Vector3 move, moveVector;

    [Header("Direction")]
    public bool isCrouching, isRunning, isJumping, justJumped;
    public float speedMagnitude;
    public float currentCamY;
    public bool isGrounded => cc.isGrounded;

    private float stepTimer;
    public LayerMask floorMask; // Настрой слой пола в инспекторе

    private bool jumped;

    [Header("Счётчик прыжков")]
    [SerializeField] private bool показыватьСчётчикПрыжков = true;
    [SerializeField] private int размерТекстаСчётчика = 22;
    [SerializeField] private Vector2 позицияСчётчика = new Vector2(24f, 24f);
    private int количествоПрыжков;

    public int КоличествоПрыжков => количествоПрыжков;

    void OnGUI()
    {
        if (!показыватьСчётчикПрыжков)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = Mathf.Max(12, размерТекстаСчётчика);
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = Color.white;
        style.padding = new RectOffset(10, 10, 6, 6);

        string текст = "ПРЫЖКИ: " + количествоПрыжков;
        Vector2 размер = style.CalcSize(new GUIContent(текст));
        Rect фон = new Rect(позицияСчётчика.x, позицияСчётчика.y, размер.x + 12f, размер.y + 8f);

        Color старыйЦвет = GUI.color;
        GUI.color = new Color(0.035f, 0.035f, 0.055f, 0.82f);
        GUI.DrawTexture(фон, Texture2D.whiteTexture);
        GUI.color = старыйЦвет;
        GUI.Label(new Rect(фон.x + 6f, фон.y + 4f, размер.x, размер.y), текст, style);
    }
    public Terrain terrain; // 👉 перетаскиваешь террайн сюда
    public СмертьИгрока смерть;
    private string savePath;



    void Start()
    {
        cc = GetComponent<CharacterController>();

        if (string.IsNullOrEmpty(СлотСохранения.текущийПутьСлота))
        {
            
            return;
        }
        string папкаОбъектов = Path.Combine(СлотСохранения.текущийПутьСлота, "Игрок");

        // 👉 создаём папку если её нет
        if (!Directory.Exists(папкаОбъектов))
            Directory.CreateDirectory(папкаОбъектов);
        savePath = Path.Combine(папкаОбъектов, "playerSave.json");

        LoadPlayer();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // --------------------- UNITY ---------------------------
    public void SavePlayer()
    {
        PlayerSaveData data = new PlayerSaveData();

        data.posX = transform.position.x;
        data.posY = transform.position.y;
        data.posZ = transform.position.z;

        data.rotY = transform.eulerAngles.y;

        data.isCrouching = isCrouching;

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(savePath, json);

       
    }

    public void LoadPlayer()
    {
        if (!File.Exists(savePath))
            return;

        string json = File.ReadAllText(savePath);
        PlayerSaveData data = JsonUtility.FromJson<PlayerSaveData>(json);

        CharacterController controller = GetComponent<CharacterController>();
        controller.enabled = false; // 🔥 ВАЖНО!

        transform.position = new Vector3(data.posX, data.posY, data.posZ);
        transform.eulerAngles = new Vector3(0, data.rotY, 0);

        isCrouching = data.isCrouching;

        controller.enabled = true;

      
    }

    void Update()
    {

        if (смерть.умер)
        {
            return;

        }
        if (инвентарь.Стоп)
        {
            return;
        }


       

        HandleMovement();
        HandleFootsteps();
        игрок.HandleCrouch();
        камера.HandleCameraEffects();
        фов.HandleFOV();

        // Landing
        if (!isGrounded)
            приземление.airTime += Time.deltaTime;
        else
        {
            if (приземление.airTime > 0.15f)
                приземление.приземлениеY = -приземление.приземлениеСила;

            приземление.airTime = 0;
        }

        приземление.приземлениеY = Mathf.Lerp(
            приземление.приземлениеY,
            0,
            Time.deltaTime * приземление.приземлениеСглаживание
        );

        if (isGrounded && jumped)
        {
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Приземление", transform.position);
            jumped = false; // Больше не прыгали
        }
    }
    int GetTextureIndexAt(Vector3 worldPos)
    {
        if (terrain == null) return 0;

        TerrainData data = terrain.terrainData;

        // Переводим мировые координаты в координаты террейна
        Vector3 terrainPos = worldPos - terrain.transform.position;

        int mapX = Mathf.Clamp(Mathf.FloorToInt((terrainPos.x / data.size.x) * data.alphamapWidth), 0, data.alphamapWidth - 1);
        int mapZ = Mathf.Clamp(Mathf.FloorToInt((terrainPos.z / data.size.z) * data.alphamapHeight), 0, data.alphamapHeight - 1);

        float[,,] splatmap = data.GetAlphamaps(mapX, mapZ, 1, 1);

        // ищем текстуру с максимальным весом
        int index = 0;
        float maxWeight = 0f;
        int layers = splatmap.GetLength(2);

        for (int i = 0; i < layers; i++)
        {
            float weight = splatmap[0, 0, i];
            if (weight > maxWeight)
            {
                maxWeight = weight;
                index = i;
            }
        }

        return index;
    }
    void HandleFootsteps()
    {
        if (!isGrounded)
        {
            stepTimer = 0f;
            return;
        }

        bool isMoving = speedMagnitude > 0.1f;

        if (!isMoving)
        {
            stepTimer = 0f;
            return;
        }

        // Проверка пола
        if (!Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 2f, floorMask))
            return;

        float delay = isRunning ? 0.3f : 0.6f;

        stepTimer += Time.deltaTime; // 🔹 ВАЖНО: увеличиваем таймер

        if (stepTimer >= delay)
        {
            stepTimer = 0f;

            int tex = GetTextureIndexAt(hit.point);

            // пример: 0 — трава, 1 — песок
            if (tex == 0)
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Шаг_Трава", hit.point);
            else if (tex == 1)
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Шаг_Песок", hit.point);
            else
                ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Шаг_Трава", hit.point); // дефолт
        }
    }

    // --------------------- MOVEMENT HANDLER ---------------------------
    void HandleMovement()
    {
        Vector3 f = transform.forward;
        Vector3 r = transform.right;

        float x = Input.GetAxis("Horizontal");
        float y = Input.GetAxis("Vertical");

        bool wantsRun = Input.GetKey(СкриптДляНажатияНаКлавиши.Instance.runKey) && !isCrouching;
        float speed = isCrouching ? crouchSpeed : (wantsRun ? runSpeed : walkSpeed);

        // Направления
        сторон.moveLeft = x < -0.1f;
        сторон.moveRight = x > 0.1f;
        сторон.moveForward = y > 0.1f;
        сторон.moveBackward = y < -0.1f;

        moveVector = new Vector3(x, 0, y);
        Vector3 direction = (f * y + r * x).normalized;
        // Горизонтальное движение
        float yVel = move.y;
        move = (f * y + r * x) * speed;
        move.y = yVel;

        // Прыжок
        if ((Input.GetKeyDown(СкриптДляНажатияНаКлавиши.Instance.jumpKey) && isGrounded && !isCrouching))
        {
            move.y = jumpPower;
            количествоПрыжков++;
            justJumped = true;
            ЗвуковойЭфект.Instance.ПроигратьЗвук3Д("Прыжок", transform.position);
            jumped = true;
        }

        // Гравитация
        if (!isGrounded)
            move.y -= gravity * Time.deltaTime;

        cc.Move(move * Time.deltaTime);

        // Состояния
        speedMagnitude = new Vector2(x, y).magnitude;
        isRunning = wantsRun && speedMagnitude > 0.1f;

        if (isJumping && move.y < 0)
            isJumping = false;
    }
}