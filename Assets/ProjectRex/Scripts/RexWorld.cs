using System.Collections.Generic;
using HelixCity;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectRex
{
    [DisallowMultipleComponent]
    public sealed class RexWorld : MonoBehaviour
    {
        public TextAsset cityData;
        public WorldConfiguration locomotion;
        public GameObject explorerVisual, civilianVisual;
        public Material architecture, asphalt, pavement, signs, water, sky, rain;
        public AudioClip marketAmbience, coastAmbience, monsoonAmbience, monsoonThunder;
        public bool enablePopulation = true;
        public TextAsset showcaseLayout, showcaseGeometry, showcaseVehicles;
        public Material showcaseSurfaces, showcaseSigns;
        public GameObject[] showcasePeople;
        public TextAsset neighborhoodLayout, neighborhoodGeometry, neighborhoodFleet;
        public Material neighborhoodSigns;
        public RexTraversalTuning traversal = new RexTraversalTuning();
        [Range(48,180)] public float touchStickRadius = 80;
        [Range(.65f,1.5f)] public float touchActionScale = 1;
        [Range(0,70)] public float touchActionRightInset = 20;
        [Range(0,70)] public float touchActionBottomInset = 20;
        [Range(.04f,.35f)] public float touchLookSensitivity = .12f;

        public RexLayout Layout { get; private set; }
        public Transform Player { get; private set; }
        public RexTraversalController Traversal { get; private set; }
        public Vector3 Spawn { get; private set; }
        public EnvironmentController Environment { get; private set; }
        public RexShowcase Showcase { get; private set; }
        public RexNeighborhood Neighborhood { get; private set; }
        public int ActiveTiles => chunks.Count;
        public event System.Action<float> TileLoaded;

        sealed class Chunk
        {
            public GameObject root;
            public bool near;
            public readonly List<Mesh> meshes = new List<Mesh>();
        }

        readonly Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();
        readonly List<Vector2Int> pending = new List<Vector2Int>();
        readonly List<Vector2Int> removed = new List<Vector2Int>();
        Vector2Int currentTile = new Vector2Int(int.MinValue, int.MinValue);
        Transform geography;
        WorldConfiguration playerConfiguration;
        Mesh waterMesh;

        void Awake()
        {
            if (!cityData || !locomotion || !explorerVisual || !architecture || !asphalt ||
                !pavement || !signs || !water || !sky || !rain)
            {
                Debug.LogError("Rudrapur is missing a referenced scene asset.", this);
                enabled = false;
                return;
            }

            Layout = RexLayout.Read(cityData);
            if (showcaseLayout)
            {
                try { Showcase = new RexShowcase(showcaseLayout,showcaseGeometry,showcaseVehicles,showcaseSurfaces,showcaseSigns); }
                catch (System.IO.InvalidDataException error)
                {
                    Debug.LogError($"Bazaar Avenue assets are invalid: {error.Message}",this);
                    enabled=false;
                    return;
                }
            }
            if (Showcase != null && neighborhoodLayout)
            {
                try
                {
                    Neighborhood = new RexNeighborhood(neighborhoodLayout,neighborhoodGeometry,neighborhoodFleet,
                        showcaseSurfaces,neighborhoodSigns);
                }
                catch (System.IO.InvalidDataException error)
                {
                    Debug.LogError($"Rudrapur Phase 3 assets are invalid: {error.Message}",this);
                }
            }
            playerConfiguration = Instantiate(locomotion);
            playerConfiguration.startHour = 15.25f;
            playerConfiguration.dayMinutes = 22;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            geography = new GameObject("Rudrapur streamed geometry").transform;
            geography.SetParent(transform, false);
            BuildWater();
            Spawn = RexLayout.At(Layout.spawn.Position, Layout.Height(Layout.spawn.Position) + .25f);
            currentTile = Tile(Layout.spawn.Position);
            Load(currentTile, true);
            Requeue();
            SpawnExplorer();
            if (Neighborhood != null) gameObject.AddComponent<RexNeighborhoodSignals>().Initialize(neighborhoodSigns);
            if (enablePopulation) gameObject.AddComponent<RexPopulation>().Initialize(this, civilianVisual);
        }

        void SpawnExplorer()
        {
            var avatar = new GameObject("Rudrapur explorer");
            avatar.transform.SetParent(transform, false);
            avatar.transform.position = Spawn;
            Player = avatar.transform;
            var capsule = avatar.AddComponent<CharacterController>();
            capsule.height = 1.8f;
            capsule.radius = .30f;
            capsule.center = Vector3.up * .9f;
            capsule.stepOffset = .32f;
            var input = avatar.AddComponent<MobileInputController>();
            input.stickRadius=touchStickRadius;
            input.actionScale=touchActionScale;
            input.actionRightInset=touchActionRightInset;
            input.actionBottomInset=touchActionBottomInset;
            input.lookSensitivity=touchLookSensitivity;
            var candidate=Resources.Load<GameObject>("RexKaelCandidate");
            var posePivot=new GameObject("Kael visual").transform;
            posePivot.SetParent(avatar.transform,false);
            var character=Instantiate(candidate ? candidate : explorerVisual,posePivot);
            RexCharacterAnimation.Bind(character,posePivot);

            var cameraObject = new GameObject("Rudrapur camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 2500;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 65;
            cameraObject.AddComponent<AudioListener>();
            var orbit = cameraObject.AddComponent<ThirdPersonCameraController>();
            orbit.target = avatar.transform;
            orbit.input = input;
            orbit.distance = 5.2f;
            orbit.SetStartHeading(0);
            var effects=avatar.AddComponent<RexTraversalEffects>();
            effects.Initialize(rain);
            Traversal=avatar.AddComponent<RexTraversalController>();
            Traversal.Initialize(this,traversal,orbit,effects);
            camera.transform.SetPositionAndRotation(Spawn + new Vector3(0, 1.65f, -orbit.distance), Quaternion.identity);

            var key = new GameObject("Rudrapur daylight").AddComponent<Light>();
            key.transform.SetParent(transform, false);
            key.type = LightType.Directional;
            key.shadows = LightShadows.Soft;
            RenderSettings.sun = key;
            Environment = gameObject.AddComponent<EnvironmentController>();
            Environment.sun = key;
            Environment.configuration = playerConfiguration;
            if (Showcase != null) gameObject.AddComponent<RexShowcaseLighting>().Initialize(this,camera);
            gameObject.AddComponent<RexWeather>().Initialize(this, camera, rain);
            gameObject.AddComponent<RexMapView>().Initialize(this);
            if (Debug.isDebugBuild && Application.isMobilePlatform)
                gameObject.AddComponent<RexPerformanceProbe>().Initialize(this);
        }

        void Update()
        {
            if (!Player) return;

            var tile = Tile(RexLayout.Flat(Player.position));
            if (!InWorld(tile) || Player.position.y < Layout.seaLevel - 4)
            {
                Traversal.ResetAt(Spawn);
                tile = Tile(Layout.spawn.Position);
            }
            if (tile != currentTile)
            {
                currentTile = tile;
                if (!chunks.TryGetValue(tile, out var ground) || !ground.near) Load(tile, true);
                Requeue();
            }

            if (pending.Count > 0)
            {
                var toLoad = pending[0];
                pending.RemoveAt(0);
                Load(toLoad, Near(toLoad));
            }
        }

        public bool CollisionReady(Vector3 position)
        {
            var tile=Tile(RexLayout.Flat(position));
            return InWorld(tile) && chunks.TryGetValue(tile,out var chunk) && chunk.near;
        }

        public void PredictTraversal(Vector3 position)
        {
            var tile=Tile(RexLayout.Flat(position));
            if (!InWorld(tile) || !Near(tile) || CollisionReady(position)) return;
            if (pending.Count>0 && pending[0]==tile) return;
            pending.Remove(tile);
            pending.Insert(0,tile);
        }

        Vector2Int Tile(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x / Layout.tileSize), Mathf.FloorToInt(p.y / Layout.tileSize));
        bool InWorld(Vector2Int tile)
        {
            int n = Layout.halfSize / Layout.tileSize;
            return tile.x >= -n && tile.x < n && tile.y >= -n && tile.y < n;
        }

        bool Near(Vector2Int tile) => Range(tile) <= 1;
        int Range(Vector2Int tile) => Mathf.Max(Mathf.Abs(tile.x - currentTile.x), Mathf.Abs(tile.y - currentTile.y));

        void Requeue()
        {
            pending.Clear();
            removed.Clear();
            foreach (var entry in chunks)
                if (Range(entry.Key) > 2) removed.Add(entry.Key);
            foreach (var key in removed) Release(key);
            for (int radius = 0; radius <= 2; radius++)
                for (int z = -radius; z <= radius; z++)
                    for (int x = -radius; x <= radius; x++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != radius) continue;
                        var tile = currentTile + new Vector2Int(x, z);
                        if (InWorld(tile) && (!chunks.TryGetValue(tile, out var existing) || existing.near != Near(tile)))
                            pending.Add(tile);
                    }
        }

        void Load(Vector2Int tile, bool near)
        {
            double start=Time.realtimeSinceStartupAsDouble;
            var chunk = new Chunk { root = new GameObject($"Rudrapur district tile {tile.x}, {tile.y}"), near = near };
            chunk.root.transform.SetParent(geography, false);
            float size = Layout.tileSize;
            Vector2 min = new Vector2(tile.x * size, tile.y * size), max = min + Vector2.one * size;
            var region = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            Mount(chunk, Terrain(region, near ? 32 : 16), architecture, near);

            var road = new RexMesh();
            var footpath = new RexMesh();
            var marking = new RexMesh();
            var props = new RexMesh();
            RexTransport.Bake(Layout, region, near, road, footpath, marking, props, Showcase != null);
            Mount(chunk, road, asphalt, near, "Roads");
            Mount(chunk, footpath, pavement, near, "Footpaths");
            Mount(chunk, marking, architecture, false, "Road markings");
            Mount(chunk, props, architecture, false, "Street furniture and road structures");
            var buildings = new RexMesh();
            var lettering = new RexMesh();
            var stairs = new RexMesh();
            for (int index=0;index<Layout.plots.Length;index++)
            {
                var plot = Layout.plots[index];
                if (!region.Contains(plot.Position)) continue;
                if (Showcase != null && Showcase.ReplacesPlot(index)) continue;
                float height = Layout.Height(plot.Position) + .11f;
                bool fullFacade = near && RexArt.UseDetail(Layout, plot);
                RexArt.Building(plot, height, fullFacade, buildings, lettering);
                if (plot.roofAccess) RexArt.RoofStairs(plot,height,buildings,stairs);
                if (near) BuildingCollision(chunk.root.transform, plot, height);
            }
            Mount(chunk, buildings, architecture, false, "Ward buildings");
            Mount(chunk, lettering, signs, false, "Multilingual signs");
            if (near && !stairs.Empty)
            {
                var mesh=stairs.Build("External stair walking surfaces");
                chunk.root.AddComponent<MeshCollider>().sharedMesh=mesh;
                chunk.meshes.Add(mesh);
            }

            if (near) MarketPaths(chunk, region);
            Showcase?.Mount(chunk.root.transform,region,near);
            Neighborhood?.Mount(chunk.root.transform,region,near);
            Release(tile);
            chunks.Add(tile, chunk);
            TileLoaded?.Invoke((float)((Time.realtimeSinceStartupAsDouble-start)*1000));
        }

        void MarketPaths(Chunk chunk, Rect region)
        {
            var court=new RexMesh();
            var props=new RexMesh();
            var signsMesh=new RexMesh();
            RexArt.Bazaar(Layout,region,court,props,signsMesh,(position,size) =>
                AddBox(chunk.root.transform,"Market counter collision",position,size,Quaternion.identity),
                Showcase != null && Showcase.ReplacesWestMarket);
            Mount(chunk,court,pavement,false,"Paved market courts");
            Mount(chunk,props,architecture,false,"Market stalls, palms and bus shelters");
            Mount(chunk,signsMesh,signs,false,"Market and bus shelter signage");
        }

        static void BuildingCollision(Transform parent, RexLayout.Plot plot, float ground)
        {
            Quaternion rotation = Quaternion.Euler(0, plot.yaw, 0);
            Vector3 center = new Vector3(plot.x, ground, plot.z);
            float roof = 3.3f * plot.floors + (plot.style == "bazaar" ? .48f : 0);
            AddBox(parent, $"Plot {plot.style}", center + Vector3.up * ((roof + .20f) * .5f),
                new Vector3(plot.width, roof + .20f, plot.depth), rotation);
            if (plot.style == "bazaar") return;
            for (int step = 0; step < 3; step++)
                AddBox(parent, "Entry step", center + rotation * new Vector3(0,.067f * (step + 1), plot.depth * .5f + .64f - step * .15f),
                    new Vector3(1.93f, .134f * (step + 1), .72f - step * .17f), rotation);
        }

        static void AddBox(Transform parent, string name, Vector3 center, Vector3 bounds, Quaternion rotation)
        {
            var box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(center, rotation);
            box.AddComponent<BoxCollider>().size = bounds;
        }

        Mesh Terrain(Rect region, int resolution)
        {
            int row = resolution + 1;
            var vertices = new Vector3[row * row];
            var colors = new Color32[vertices.Length];
            var normals = new Vector3[vertices.Length];
            var indices = new int[resolution * resolution * 6];
            int triangle = 0;
            for (int z = 0; z <= resolution; z++)
                for (int x = 0; x <= resolution; x++)
                {
                    int i = z * row + x;
                    Vector2 point = region.min + region.size * new Vector2((float)x / resolution, (float)z / resolution);
                    float height = Layout.Height(point);
                    // Subdivide the shared coarse boundary without opening a crack against the far tile.
                    if (resolution == 32)
                    {
                        Vector2 offset = (x == 0 || x == resolution) && (z & 1) != 0 ? Vector2.up :
                            (z == 0 || z == resolution) && (x & 1) != 0 ? Vector2.right : Vector2.zero;
                        if (offset != Vector2.zero)
                        {
                            offset *= region.width / resolution;
                            height = (Layout.Height(point - offset) + Layout.Height(point + offset)) * .5f;
                        }
                    }
                    vertices[i] = RexLayout.At(point, height);
                    float dx = Layout.Height(point + Vector2.right * 2) - Layout.Height(point - Vector2.right * 2);
                    float dz = Layout.Height(point + Vector2.up * 2) - Layout.Height(point - Vector2.up * 2);
                    normals[i] = new Vector3(-dx, 4, -dz).normalized;
                    var sand = new Color(.64f, .56f, .39f);
                    var scrub = new Color(.33f, .41f, .29f);
                    var stone = new Color(.39f, .35f, .29f);
                    Color tint = height < 2 ? sand : Color.Lerp(scrub, stone, Mathf.Clamp01((height - 65) / 150));
                    if (Layout.InSlice(point)) tint = new Color(.60f, .54f, .43f);
                    float noise = Mathf.PerlinNoise(point.x / 107 + 59, point.y / 103 + 67);
                    tint *= Mathf.Lerp(.75f, 1.15f, noise);
                    tint.a = 0;
                    colors[i] = tint;
                    if (x == resolution || z == resolution) continue;
                    indices[triangle++] = i; indices[triangle++] = i + row; indices[triangle++] = i + row + 1;
                    indices[triangle++] = i; indices[triangle++] = i + row + 1; indices[triangle++] = i + 1;
                }

            var mesh = new Mesh { name = "Rudrapur ground" };
            mesh.vertices = vertices; mesh.colors32 = colors; mesh.normals = normals; mesh.triangles = indices;
            mesh.RecalculateBounds();
            return mesh;
        }

        void BuildWater()
        {
            var plain = new RexMesh();
            float r = Layout.halfSize * 2.2f, y = Layout.seaLevel;
            plain.Face(new Vector3(-r, y, -r), new Vector3(-r, y, r), new Vector3(r, y, r), new Vector3(r, y, -r), Color.white);
            waterMesh = plain.Build("Estuary water surface");
            var ocean = new GameObject("Coastal, river and reservoir water");
            ocean.transform.SetParent(geography, false);
            ocean.AddComponent<MeshFilter>().sharedMesh = waterMesh;
            var renderer = ocean.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = water;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void Mount(Chunk chunk, RexMesh batch, Material mat, bool collision, string name)
        {
            if (!batch.Empty) Mount(chunk, batch.Build(name), mat, collision);
        }

        static void Mount(Chunk chunk, Mesh mesh, Material material, bool collision)
        {
            var obj = new GameObject(mesh.name);
            obj.transform.SetParent(chunk.root.transform, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collision) obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            chunk.meshes.Add(mesh);
        }

        void Release(Vector2Int tile)
        {
            if (!chunks.TryGetValue(tile, out var old)) return;
            old.root.SetActive(false);
            Destroy(old.root);
            foreach (var mesh in old.meshes) Destroy(mesh);
            chunks.Remove(tile);
        }

        void OnDestroy()
        {
            removed.Clear();
            removed.AddRange(chunks.Keys);
            foreach (var tile in removed) Release(tile);
            if (waterMesh) Destroy(waterMesh);
            if (playerConfiguration) Destroy(playerConfiguration);
            Neighborhood?.Dispose();
            Showcase?.Dispose();
        }
    }
}
