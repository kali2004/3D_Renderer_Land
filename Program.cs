using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Common.Input;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;
using System;
using System.Linq.Expressions;
using ZPG;

public class Program : GameWindow {
    const int POINT_SIZE = 10;
    float mouseSensitivity = 1f;

    public Program(string mapPath) : base(GameWindowSettings.Default, new NativeWindowSettings()
    {
        ClientSize = new Vector2i(1280, 720),
        Profile = ContextProfile.Core,
        Flags = ContextFlags.Default,
        API = ContextAPI.OpenGL,
        APIVersion = new Version(3, 3),
    })
    {
        // Save the path to use later in OnLoad
        this.pathToMap = mapPath;
    }

    //Model model;
    List<SceneObject> Objects = new();
    Shader shader;
    Viewport viewport;
    Camera camera;
    Light light;
    Light moon;
    TerrainData terrainData;
    string pathToMap;
    private float totalTime = 0.0f;        // Celkový čas běhu hry
    private float daySpeed = 0.1f;         // Rychlost střídání dne a noci
    private float orbitRadius = 600.0f;    // Jak daleko jsou tělesa (musí být větší než půlka mapy!)

    Shader sunShader;
    Model sunModel;

    public static void Main(string[] args)
    {
        string path = "maps/hruba_skala_objekty.png";

        if (args.Length > 0)
        {
            path = args[0];
        }

        new Program(path).Run();

    }


    Model treeModel;
    List<Vector3> treePositions = new List<Vector3>();

    Model rockModel;
    List<Vector3> rockPositions = new List<Vector3>();

    protected override void OnLoad()
    {
        base.OnLoad();   

        Console.WriteLine("GL_VERSION:  " + GL.GetString(StringName.Version));
        Console.WriteLine("GL_RENDERER: " + GL.GetString(StringName.Renderer));
        GL.GetInteger(GetPName.ContextFlags, out int ctxFlags);
        GL.GetInteger(GetPName.ContextProfileMask, out int profileMask);
        Console.WriteLine($"FORWARD COMPATIBILTY: {(ctxFlags & 0x1) != 0}");
        Console.WriteLine($"COMPATIBILITY: {(profileMask & 0x2) != 0} ");
        CursorState |= CursorState.Grabbed;

        // In C#, args[0] is the FIRST argument passed (unlike C++ where it's the exe name)

        viewport = new Viewport();
        viewport.ClientSize = ClientSize;
        camera = new CameraFPS();
        camera.Position = new Vector3(50f, 20f, 50f);
        light = Light.CreatePoint(new Vector3(500, 300, 0), new Vector3(1.0f, 1.0f, 0.8f), 1);
        moon = Light.CreatePoint(new Vector3(500, -300, 0), new Vector3(0.2f, 0.2f, 0.5f), 1);


        var (treeVerts, treeTris) = ObjLoader.Load("palma.obj");
        // Srovnáme strom tak, aby seděl na zemi a byl vysoký přesně 5 metrů
        ObjLoader.NormalizeScaleAndCenter(treeVerts, 5.0f);
        treeModel = new Model(treeVerts, treeTris);

        // Načtení kamene
        var (rockVerts, rockTris) = ObjLoader.Load("Rock.obj");
        // Srovnáme kámen tak, aby seděl na zemi a byl vysoký 1.5 metru
        ObjLoader.NormalizeScaleAndCenter(rockVerts, 1.5f);
        rockModel = new Model(rockVerts, rockTris);

        terrainData = TerrainLoader.LoadFromPng(pathToMap); 

        var (vert, tri) = TerrainMeshGenerator.GenerateMesh(terrainData);
         Objects.Add(new Model(vert, tri));

        shader = new Shader("shaders/basic.vert", "shaders/basic.frag");

        sunShader = new Shader("shaders/basic.vert", "shaders/sun.frag");

        var (sunVerts, sunTris) = ObjLoader.Load("Rock.obj"); // nebo použij model kamene pro test
        ObjLoader.NormalizeScaleAndCenter(sunVerts, 1.0f); // Vycentrujeme a nastavíme základní velikost na 1m
        sunModel = new Model(sunVerts, sunTris);

        for (int z = 0; z < terrainData.Height; z++)
        {
            for (int x = 0; x < terrainData.Width; x++)
            {
                byte objectType = terrainData.Objects[x, z];

                // If there is an object here (1 = tree, 2 = rock)
                if (objectType > 0)
                {
                    // Convert grid coordinates to world coordinates (0.5m spacing)
                    float worldX = x * 0.5f;
                    float worldZ = z * 0.5f;

                    // Crucial: Use your new method to find the exact height so they sit ON the ground
                    float worldY = terrainData.GetHeightAt(worldX, worldZ);

                    Vector3 position = new Vector3(worldX, worldY, worldZ);

                    if (objectType == 1)
                    {
                        treePositions.Add(position);
                    }
                    else if (objectType == 2)
                    {
                        rockPositions.Add(position);
                    }
                }
            }
        }
    }

    protected override void OnResize(ResizeEventArgs e)
    {
        base.OnResize(e);
        viewport.ClientSize = ClientSize;

    }

    protected override void OnUpdateFrame(FrameEventArgs args)
    {
        if (KeyboardState.IsKeyDown(Keys.Escape))
            Close();
        if (KeyboardState.IsKeyPressed(Keys.F))
        {
            if (WindowState == WindowState.Fullscreen)
                WindowState = WindowState.Normal;
            else
                WindowState = WindowState.Fullscreen;
        }

        var fpsCamera = camera as CameraFPS;
        if (fpsCamera == null) return;

        // 1. Rozhlížení myší
        // Použijeme MouseState.Delta pro získání rozdílu pohybu od minulého snímku
        var mouse = MouseState;
        fpsCamera.Yaw += mouse.Delta.X * mouseSensitivity;
        fpsCamera.Pitch -= mouse.Delta.Y * mouseSensitivity; // Mínus invertuje osu Y na standardní

        // 2. Pohyb klávesnicí (WASD)
        var input = KeyboardState;
        Vector3 movement = Vector3.Zero;

        if (input.IsKeyDown(Keys.W)) movement += fpsCamera.Front; // Vpřed
        if (input.IsKeyDown(Keys.S)) movement -= fpsCamera.Front; // Vzad
        if (input.IsKeyDown(Keys.A)) movement -= fpsCamera.Right; // Úkrok vlevo    
        if (input.IsKeyDown(Keys.D)) movement += fpsCamera.Right; // Úkrok vpravo

         movement.Y = 0;
        // Podle zadání "kombinace kláves nesmí zvyšovat rychlost" (např. W + D nesmí být rychlejší)
        // Musíme výsledný vektor pohybu normalizovat.
        if (movement.Length > 0)
        {
            movement = movement.Normalized();
            Vector3 nextPosition = fpsCamera.Position + movement * fpsCamera.Speed * (float)args.Time;

            // Prevent walking off the map
            float maxX = (terrainData.Width - 1) * 0.5f;
            float maxZ = (terrainData.Height - 1) * 0.5f;
            nextPosition.X = MathHelper.Clamp(nextPosition.X, 0, maxX - 0.1f);
            nextPosition.Z = MathHelper.Clamp(nextPosition.Z, 0, maxZ - 0.1f);

            // Calculate height at the new position
            float groundHeight = terrainData.GetHeightAt(nextPosition.X, nextPosition.Z);

            // Set camera exactly 1.8 meters above ground
            nextPosition.Y = groundHeight + 1.8f;

            if (ObjectsDetection(fpsCamera.Position, nextPosition - fpsCamera.Position))
            {
                // If collision detected, do not move
                nextPosition = fpsCamera.Position;
            }
            else
            {
                fpsCamera.Position = nextPosition;
            }

        }
        else
        {
            // If not moving, keep updating height in case the ground changes
            float groundHeight = terrainData.GetHeightAt(fpsCamera.Position.X, fpsCamera.Position.Z);
            fpsCamera.Position = new Vector3(fpsCamera.Position.X, groundHeight + 1.8f, fpsCamera.Position.Z);
        }
        /*
        if (input.IsKeyDown(Keys.Space) && fpsCamera.IsGrounded)
        {
            fpsCamera.VelocityY = fpsCamera.JumpForce;
            fpsCamera.IsGrounded = false;
        }

        if(!fpsCamera.IsGrounded)
        {
            fpsCamera.VelocityY -= fpsCamera.Gravity * (float)args.Time;
            float nextY = fpsCamera.Position.Y + fpsCamera.VelocityY * (float)args.Time;
            // Check if we hit the ground
            float groundHeight = terrainData.GetHeightAt(fpsCamera.Position.X, fpsCamera.Position.Z);
            if (nextY <= groundHeight + 1.8f)
            {
                nextY = groundHeight + 1.8f;
                fpsCamera.IsGrounded = true;
                fpsCamera.VelocityY = 0;
            }
            fpsCamera.Position = new Vector3(fpsCamera.Position.X, nextY, fpsCamera.Position.Z);
        }
        else
        {
            fpsCamera.IsGrounded = false;
            fpsCamera.VelocityY = 0;
        }
        */
        camera.Update((float)args.Time);
        foreach (var obj in Objects) obj.Update((float)args.Time);

        //update total time for sun and moon movement
        totalTime += (float)args.Time * daySpeed;

        base.OnUpdateFrame(args);
    }

    double fps = 0;


    void DrawScene(Viewport viewport, Camera camera, SceneObject gizmo)
    {
        var (pos, size) = viewport.GetPixelViewport();
        GL.Enable(EnableCap.ScissorTest);
        GL.Scissor(pos.X, pos.Y, size.X, size.Y);
        GL.Viewport(pos.X, pos.Y, size.X, size.Y);

        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);
        GL.Enable(EnableCap.DepthTest);

        Vector3 mapCenter = new Vector3(terrainData.Width * 0.5f, 0, terrainData.Height * 0.5f);

        float sunX = (float)Math.Cos(totalTime) * orbitRadius;
        float sunY = (float)Math.Sin(totalTime) * orbitRadius;
        light.Position = new Vector4(mapCenter + new Vector3(sunX, sunY, 0), 1.0f);

        moon.Position = new Vector4(mapCenter + new Vector3(-sunX, -sunY, 0), 1.0f);

        shader.Use();

        var projection = camera.GetProjectionMatrix(viewport.GetAspectRatio());
        shader.SetUniform("projection", projection);

        var view = camera.ViewMatrix;
        shader.SetUniform("view", view);

        if (light.Position.Y < 0)
        {
            light.Intensity = 0; // Slunce pod obzorem, žádné světlo
        }
            else
            {
                light.Intensity = 1; // Slunce nad obzorem, plná intenzita
            }
    
            if (moon.Position.Y < 0)
            {
                moon.Intensity = 0; // Měsíc pod obzorem, žádné světlo
            }
            else
            {
                moon.Intensity = 1.0f; // Měsíc nad obzorem, plná intenzita
        }

        shader.SetUniform("lightPosWorld", light.Position);
        shader.SetUniform("lightColor", light.Color);
        shader.SetUniform("lightIntensity", light.Intensity);


        shader.SetUniform("moonPosWorld", moon.Position);
        shader.SetUniform("moonColor", moon.Color);
        shader.SetUniform("moonIntensity", moon.Intensity);


        shader.SetUniform("cameraPosWorld", camera.Position);

        shader.SetUniform("objectColor", new Vector3(0.6f, 0.5f, 0.2f));
        foreach (var obj in Objects)
        {
            var model = obj.ModelMatrix;
            shader.SetUniform("model", model);
            obj.Draw();
        }

        shader.SetUniform("objectColor", new Vector3(0.1f, 0.4f, 0.1f));
        foreach (Vector3 positionTree in treePositions)
        {
            // Create a model matrix that moves the object to 'pos'
            // You can also add a CreateScale() here if your tree model is too big/small
            Matrix4 objectModelMatrix = Matrix4.CreateTranslation(positionTree);

            // Send the new matrix to the shader
            shader.SetUniform("model", objectModelMatrix);

            // Draw the geometry
            treeModel.Draw();
        }

        shader.SetUniform("objectColor", new Vector3(0.5f, 0.5f, 0.5f));
        foreach (Vector3 rockPos in rockPositions)
        {
            Matrix4 objectModelMatrix = Matrix4.CreateTranslation(rockPos);
            shader.SetUniform("model", objectModelMatrix);
            rockModel.Draw();
        }

        //Move Sun and Moon


        sunShader.Use();

        // Pošleme mu kameru (aby věděl, odkud se díváme)
        projection = camera.GetProjectionMatrix(viewport.GetAspectRatio());
        sunShader.SetUniform("projection", projection);
        sunShader.SetUniform("view", camera.ViewMatrix);

        // Barva slunce - nastavíme na stejnou "Teplou bílou / žlutou", jako má světlo
        sunShader.SetUniform("sunColor", new Vector3(1.0f, 0.95f, 0.85f));

        // Vypočítáme pozici a velikost slunce
        // Protože je světlo 500 jednotek daleko, musíme ho zvětšit např. 30x, aby bylo na obloze vidět
        Matrix4 sunMatrix = Matrix4.CreateScale(180f) * Matrix4.CreateTranslation(new Vector3(light.Position));
        sunShader.SetUniform("model", sunMatrix);

        // Vykreslíme model
        rockModel.Draw();

        projection = camera.GetProjectionMatrix(viewport.GetAspectRatio());
        sunShader.SetUniform("projection", projection);
        sunShader.SetUniform("view", camera.ViewMatrix);

        // Barva slunce - nastavíme na stejnou "Teplou bílou / žlutou", jako má světlo
        sunShader.SetUniform("sunColor", new Vector3(0.5f, 0.7f, 1.0f));

        // Vypočítáme pozici a velikost slunce
        // Protože je světlo 500 jednotek daleko, musíme ho zvětšit např. 30x, aby bylo na obloze vidět
        Matrix4 moonMatrix = Matrix4.CreateScale(90f) * Matrix4.CreateTranslation(new Vector3(moon.Position.X, moon.Position.Y, moon.Position.Z));
        sunShader.SetUniform("model", moonMatrix);

        // Vykreslíme model
        rockModel.Draw();

        // Vrátime zpět původní shader, aby se v dalším snímku terén nevykresloval jako slunce!
        shader.Use();

    }

    protected override void OnRenderFrame(FrameEventArgs args)
    {
        GL.ClearColor(0.5f,0.8f,0.9f,0);
        DrawScene(viewport, camera, camera);

        SwapBuffers();

        fps = 0.95 * fps + 0.05 * (1 / args.Time);
        Title = $"FPS: {fps:0}";
    }

    override protected void OnUnload()
    {
        base.OnUnload();
        shader.Dispose();

        foreach (var obj in Objects) obj.Dispose();
    }

    private bool ObjectsDetection(Vector3 position, Vector3 movement)
    {

        foreach (var treePos in treePositions)
        {
            if (treePos.X > position.X + movement.X - 0.5f && treePos.X < position.X + movement.X + 0.5f &&
                treePos.Z > position.Z + movement.Z - 0.5f && treePos.Z < position.Z + movement.Z + 0.5f)
            {
                return true; // Detekováno, že se pohybujeme do prostoru stromu
            }  
        }
        foreach (var rockPos in rockPositions)
        {
            if (rockPos.X > position.X + movement.X - 0.5f && rockPos.X < position.X + movement.X + 0.5f &&
                rockPos.Z > position.Z + movement.Z - 0.5f && rockPos.Z < position.Z + movement.Z + 0.5f)
            {
                return true; // Detekováno, že se pohybujeme do prostoru stromu
            }
        }
        return false;
    }
}
