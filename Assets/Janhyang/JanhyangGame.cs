using System;
using System.Collections.Generic;
using UnityEngine;
using Janhyang;

public sealed class JanhyangGame : MonoBehaviour, ISurface
{
    Client client;
    Texture2D image, art;
    Color32[] pixels;
    Font face;
    AudioSource voice;
    AudioClip stream;
    readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
    float lastRender = -1;
    bool focus = true, wasLocked;
    void Awake()
    {
        Application.targetFrameRate = 60;
        Application.runInBackground = true;
        client = new Client(960, 540);
        FriendLink.DirectoryOverride = System.IO.Path.Combine(Application.streamingAssetsPath,"JanhyangLink");
        client.LoadOptions(PlayerPrefs.GetInt("janhyang.volume", 8), PlayerPrefs.GetInt("janhyang.sensitivity", 3));
        art = Resources.Load<Texture2D>("TitleArt");
        var surfaces = Resources.Load<TextAsset>("ChamberMaterials");
        if (surfaces != null) client.Scene.SetMaterials(surfaces.bytes);
        var sky=Resources.Load<TextAsset>("BellSky");
        if(sky!=null) client.Scene.SetBellSky(sky.bytes);
        string dataDir = System.IO.Path.Combine(Application.persistentDataPath,"Records");
        client.Book.Open(dataDir);
        client.Profile.Open(dataDir);
        client.Scene.Theme = client.Profile.ActiveTheme;
        client.ServerAddress=PlayerPrefs.GetString("janhyang.server","");
        client.Preferences(PlayerPrefs.GetInt("janhyang.captions",0)!=0,PlayerPrefs.GetInt("janhyang.steady",0)!=0,PlayerPrefs.GetInt("janhyang.music",1)!=0,PlayerPrefs.GetInt("janhyang.fov",82),PlayerPrefs.GetInt("janhyang.english",0)!=0,PlayerPrefs.GetInt("janhyang.fps",0)!=0);
        client.SavePreferences = delegate
        {
            PlayerPrefs.SetString("janhyang.server",client.ServerAddress);
            PlayerPrefs.SetInt("janhyang.captions",client.Captions ? 1 : 0);
            PlayerPrefs.SetInt("janhyang.steady",client.Steady ? 1 : 0);
            PlayerPrefs.SetInt("janhyang.music",client.Music ? 1 : 0);
            PlayerPrefs.SetInt("janhyang.fov",client.FieldOfView);
            PlayerPrefs.SetInt("janhyang.english",Loc.English ? 1 : 0);
            PlayerPrefs.SetInt("janhyang.fps",client.ShowFps ? 1 : 0);
            PlayerPrefs.Save();
        };
        client.SaveOptions = delegate (int volume, int sensitivity)
        {
            PlayerPrefs.SetInt("janhyang.volume", volume);
            PlayerPrefs.SetInt("janhyang.sensitivity", sensitivity);
            PlayerPrefs.Save();
        };
        client.Copy = delegate (string t)
        {
            GUIUtility.systemCopyBuffer = t;
        };
        client.Exit = delegate
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#else
            Application.Quit();
#endif
        };
        image = new Texture2D(client.Scene.Width, client.Scene.Height, TextureFormat.RGBA32, false);
        image.filterMode = FilterMode.Bilinear;
        image.wrapMode = TextureWrapMode.Clamp;
        pixels = new Color32[client.Scene.Pixels.Length];
        face = Font.CreateDynamicFontFromOSFont(new string[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 28);
        var camera = gameObject.AddComponent<Camera>();
        camera.cullingMask = 0;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.07f, .09f, .08f);
        gameObject.AddComponent<AudioListener>();
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.loop = true;
        voice.spatialBlend = 0;
        var sound = client.Sound;
        stream = AudioClip.Create("시험실 입체음", Soundscape.Rate, 2, Soundscape.Rate, true, sound.Fill);
        voice.clip = stream;
        voice.Play();
        Upload();
    }

    void Upload()
    {
        client.RenderWorld();
        int w = image.width, h = image.height;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int argb = client.Scene.Pixels[y * w + x];
                pixels[(h - 1 - y) * w + x] = new Color32((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, 255);
            }

        image.SetPixels32(pixels);
        image.Apply(false, false);
    }

    void Update()
    {
        if (client == null)
            return;
        bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        if (Input.GetKeyDown(KeyCode.Escape))
            client.Esc();
        if (!client.InGame && (Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow)))
            client.Navigate(shift || Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 1);
        if (client.EditingText)
        {
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.LeftCommand);
            if (ctrl && Input.GetKeyDown(KeyCode.A))
                client.ClearInput();
            if (ctrl && Input.GetKeyDown(KeyCode.V))
                client.Append(GUIUtility.systemCopyBuffer);
            if (!ctrl)
                foreach (char c in Input.inputString)
                    if (c == '\b')
                        client.Backspace();
                    else if (!char.IsControl(c))
                        client.Append(c.ToString());
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            client.Enter();
        client.MapHeld=client.InGame && focus && Input.GetKey(KeyCode.M);
        if (client.InGame && focus)
        {
            client.Net.Local.Side = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            client.Net.Local.Forward = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
            client.Net.Local.Quiet = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            client.Net.Local.Block=Input.GetMouseButton(1) || Input.GetKey(KeyCode.G);
            if(Input.GetKeyDown(KeyCode.T)) client.Collect();
            if(Input.GetKeyDown(KeyCode.H)) client.Mend();
            if(Input.GetKeyDown(KeyCode.B)) client.UseSupply();
            if(Input.GetKeyDown(KeyCode.Alpha3)) client.Weapon(2);
            if(Input.GetKeyDown(KeyCode.C)) client.CastFlame();
            if(Input.GetKeyDown(KeyCode.X)) client.TakeFlight();
            float dt = Time.unscaledDeltaTime;
            if (wasLocked)
                client.AimMouse(Input.GetAxisRaw("Mouse X") * .036f, Input.GetAxisRaw("Mouse Y") * .036f);
            client.Aim(((Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0)) * dt * 1.9f, ((Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0)) * dt * 1.4f);
            if (Input.GetKeyDown(KeyCode.Q))
                client.Ability(0, shift);
            if (Input.GetKeyDown(KeyCode.E))
                client.Ability(1, shift);
            if (Input.GetKeyDown(KeyCode.R))
                client.Restore();
            if (Input.GetKeyDown(KeyCode.Alpha1))
                client.Weapon(0);
            if (Input.GetKeyDown(KeyCode.Alpha2))
                client.Weapon(1);
            if (Input.GetMouseButtonDown(0))
                client.Attack(true);
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.G))
                client.Guard();
            if (Input.GetKeyDown(KeyCode.Space)) client.Jump();
            if (Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(2) || Input.GetMouseButtonDown(3)) client.Dash();
            if (Input.GetKeyDown(KeyCode.V))
                client.Decoy();
        }
        else
        {
            client.Net.Local.Side = client.Net.Local.Forward = 0;
            client.Net.Local.Fire = false;
            client.Net.Local.Block=false;
            if (focus)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) client.Weapon(0);
                if (Input.GetKeyDown(KeyCode.Alpha2)) client.Weapon(1);
                if (Input.GetKeyDown(KeyCode.Alpha3)) client.Weapon(2);
                float sc = Scale();
                var m = Input.mousePosition;
                float mx=(m.x-(Screen.width-1200*sc)/2)/sc, my=(Screen.height-m.y-(Screen.height-720*sc)/2)/sc;
                client.Pointer(mx,my);
                if (Input.GetMouseButtonDown(0)) client.Click(mx,my);
            }
        }

        if (Input.GetMouseButtonUp(0))
            client.Attack(false);
        client.Update(Time.unscaledDeltaTime);
        wasLocked = client.InGame && focus;
        Cursor.lockState = wasLocked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !wasLocked;
        if (Time.unscaledTime - lastRender > (client.InGame ? 1f / 64 : 1f / 22))
        {
            Upload();
            lastRender = Time.unscaledTime;
        }
    }

    float Scale()
    {
        return Mathf.Max(.01f, Mathf.Min(Screen.width / 1200f, Screen.height / 720f));
    }

    void OnGUI()
    {
        if (client == null || Event.current.type != EventType.Repaint)
            return;
        float s = Scale();
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1200 * s) / 2, (Screen.height - 720 * s) / 2, 0), Quaternion.identity, new Vector3(s, s, 1));
        client.Paint(this);
        GUI.matrix = old;
        GUI.color = Color.white;
    }

    static Color32 Tint(int rgb, int a)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)a);
    }

    public void Fill(float x, float y, float w, float h, int color, int alpha)
    {
        GUI.color = Tint(color, alpha);
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    public void Line(float x, float y, float xx, float yy, int color, float width)
    {
        Matrix4x4 old = GUI.matrix;
        float dx = xx - x, dy = yy - y;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, new Vector2(x, y));
        Fill(x, y - width / 2, Mathf.Sqrt(dx * dx + dy * dy), width, color, 255);
        GUI.matrix = old;
    }

    public void Text(string value, float x, float y, float w, float h, float size, int color, bool bold, int align)
    {
        int key = (int)size * 10 + (bold ? 3 : 0) + align;
        GUIStyle style;
        if (!styles.TryGetValue(key, out style))
        {
            style = new GUIStyle();
            style.font = face;
            style.fontSize = (int)size;
            style.wordWrap = true;
            style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            style.alignment = align == 1 ? TextAnchor.MiddleCenter : align == 2 ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            styles[key] = style;
        }

        style.normal.textColor = Tint(color, 255);
        GUI.Label(new Rect(x, y, w, h), value, style);
    }

    public void Image(float x, float y, float w, float h)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, w, h), image, ScaleMode.ScaleAndCrop, false);
    }

    public void Art(float x, float y, float w, float h)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x,y,w,h),art != null ? art : image,ScaleMode.ScaleAndCrop,false);
    }

    void OnApplicationFocus(bool value)
    {
        focus = value;
        if (!value && client != null && client.InGame && !client.Paused)
            client.Esc();
    }

    void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (voice != null)
            voice.Stop();
        if (client != null)
            client.Dispose();
        if (stream != null)
            Destroy(stream);
        if (image != null)
            Destroy(image);
        if (face != null)
            Destroy(face);
    }
}
