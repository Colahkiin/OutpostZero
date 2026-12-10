using System.Collections.Generic;
using UnityEngine;

namespace OutpostZero
{
    // Renders the rig into the same transparent layer used by the 2D characters.
    sealed class LongbowRig
    {
        const int Layer = 31;
        const int Resolution = 384;
        const float BodyHeight = 1.86f;
        static readonly Color Suit = new(.28f, .24f, .36f);
        static readonly Color Plate = new(.39f, .33f, .49f);
        static readonly Color Dark = new(.16f, .14f, .22f);
        static readonly Color Violet = new(.68f, .46f, .94f);
        static readonly Color Linen = new(.80f, .74f, .90f);
        static readonly Color HairShadow = new(.57f, .50f, .69f);
        static readonly Color Skin = new(1f, .81f, .76f);
        static readonly Color Strap = new(.27f, .235f, .30f);
        static readonly Color Buckle = new(.67f, .58f, .65f);
        readonly GameObject stage;
        readonly Camera camera;
        readonly Transform model, hips, torso, head, bow;
        readonly Limb[] arms = new Limb[2], legs = new Limb[2];
        readonly Transform arrow;
        readonly LineRenderer stringLine;
        readonly List<Mesh> meshes = new();
        readonly Material material, stringMaterial;
        readonly RenderTexture image;
        float stride, gait, draw, yaw;
        bool shown;

        static Vector3 V(float x, float y, float z) => new(x, y, z);

        public LongbowRig(Shader shader)
        {
            stage = new GameObject("Longbow 3D render stage") { hideFlags = HideFlags.HideAndDontSave };
            stage.transform.position = V(0, 0, 50);
            material = new Material(shader);
            stringMaterial = new Material(shader);
            image = new RenderTexture(Resolution, Resolution, 24, RenderTextureFormat.ARGB32);
            image.Create();

            camera = Node("Portrait camera", stage.transform).gameObject.AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.localPosition = V(0, 2.19f, -4.25f);
            camera.transform.LookAt(stage.transform.TransformPoint(V(0, 1.02f, 0)));
            camera.orthographic = true;
            camera.orthographicSize = 1.23f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            camera.targetTexture = image;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.cullingMask = 1 << Layer;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 10;

            model = Node("Root", stage.transform);
            hips = Node("Pelvis", model);
            Paint(hips,
                Oval(0, .016f, 0, .205f, .14f, .112f, Suit),
                Oval(0, .085f, -.006f, .205f, .039f, .123f, Strap),
                Oval(0, .083f, -.128f, .044f, .028f, .013f, Buckle),
                Oval(0, .083f, -.14f, .025f, .016f, .005f, Dark),
                Oval(.169f, .03f, -.078f, .061f, .075f, .05f, Strap, -12),
                Oval(-.169f, .03f, -.078f, .061f, .075f, .05f, Strap, 12),
                Oval(.174f, .055f, .081f, .062f, .067f, .051f, Strap, -12),
                Oval(-.174f, .055f, .081f, .062f, .067f, .051f, Strap, 12),
                Oval(.187f, .047f, -.125f, .013f, .014f, .006f, Buckle),
                Oval(-.187f, .047f, -.125f, .013f, .014f, .006f, Buckle));

            torso = Node("Chest", hips);
            Paint(torso,
                Oval(0, .18f, .01f, .181f, .235f, .103f, Suit),
                Oval(0, .255f, -.019f, .208f, .162f, .112f, Plate),
                Oval(0, .244f, -.105f, .097f, .103f, .034f, Suit),
                Oval(-.117f, .151f, -.085f, .012f, .084f, .014f, Violet, -16),
                Oval(.117f, .151f, -.085f, .012f, .084f, .014f, Violet, 16),
                Beam(V(-.156f,.36f,-.086f), V(-.103f,.192f,-.122f), .025f,.016f,Strap),
                Beam(V(.156f,.36f,-.086f), V(.103f,.192f,-.122f), .025f,.016f,Strap),
                Beam(V(-.126f,.317f,-.128f), V(.126f,.317f,-.128f), .018f,.017f,Strap),
                Oval(0, .317f, -.144f, .035f, .022f, .013f, Buckle),
                Oval(0, .317f, -.156f, .024f, .011f, .004f, Dark),
                Beam(V(-.14f,.37f,.081f), V(.14f,.126f,.098f), .032f,.018f,Strap),
                Beam(V(.14f,.37f,.081f), V(-.14f,.126f,.098f), .032f,.018f,Strap),
                Oval(0, .415f, 0, .064f, .074f, .065f, Dark),
                Oval(.065f, .212f, .144f, .063f, .198f, .066f, Dark, -23),
                Oval(.136f, .38f, .136f, .071f, .032f, .069f, Strap, -23),
                Oval(.138f, .398f, .137f, .058f, .018f, .055f, Dark, -23),
                Oval(.143f, .466f, .112f, .012f, .097f, .011f, Violet, -19),
                Oval(.18f, .45f, .144f, .013f, .102f, .011f, Violet, -30),
                Oval(.166f, .474f, .167f, .011f, .11f, .011f, Violet, -25),
                Oval(.127f, .447f, .174f, .011f, .093f, .011f, Violet, -18));

            head = Node("Head", torso);
            head.localPosition = V(0, .563f, -.003f);
            Paint(head,
                Oval(0, .028f, .027f, .163f, .196f, .148f, HairShadow),
                Oval(0, -.013f, -.047f, .128f, .145f, .114f, Skin),
                Oval(0, -.039f, -.157f, .022f, .025f, .023f, Skin),
                Oval(0, -.088f, -.146f, .029f, .006f, .006f, new Color(.59f,.30f,.40f)),
                Oval(0, .096f, .001f, .158f, .134f, .151f, Linen),
                Oval(-.12f, -.048f, -.04f, .048f, .151f, .092f, Linen, -14),
                Oval(.128f, -.052f, -.02f, .048f, .149f, .103f, HairShadow, 14),
                Oval(.124f, -.025f, -.069f, .042f, .163f, .081f, Linen, 16),
                Oval(-.084f, .076f, -.114f, .045f, .107f, .041f, Linen, -32),
                Oval(-.026f, .094f, -.134f, .034f, .102f, .034f, Linen, -24),
                Oval(.035f, .093f, -.128f, .04f, .083f, .037f, Linen, 22),
                Oval(.082f, .079f, -.118f, .038f, .085f, .039f, Linen, 33),
                Oval(-.113f, .047f, -.148f, .021f, .011f, .009f, Violet, -30),
                Oval(-.097f, -.027f, .107f, .058f, .131f, .062f, Linen, -23),
                Oval(-.035f, -.061f, .139f, .049f, .117f, .045f, HairShadow, -16),
                Oval(.012f, -.057f, .148f, .039f, .126f, .044f, Linen, 14),
                Oval(.060f, -.047f, .129f, .047f, .137f, .054f, Linen, 26),
                Oval(.105f, -.037f, .092f, .051f, .129f, .071f, HairShadow, 34),
                Oval(.058f, -.023f, -.146f, .036f, .019f, .012f, Dark, 9),
                Oval(-.058f, -.023f, -.146f, .036f, .019f, .012f, Dark, -9),
                Oval(.057f, -.027f, -.154f, .029f, .015f, .01f, Color.white, 9),
                Oval(-.057f, -.027f, -.154f, .029f, .015f, .01f, Color.white, -9),
                Oval(.057f, -.026f, -.164f, .014f, .015f, .007f, Violet),
                Oval(-.057f, -.026f, -.164f, .014f, .015f, .007f, Violet),
                Oval(.055f, -.022f, -.171f, .005f, .006f, .004f, Color.white),
                Oval(-.059f, -.022f, -.171f, .005f, .006f, .004f, Color.white));

            for (int i = 0; i < 2; i++)
            {
                arms[i] = MakeArm(i);
                legs[i] = MakeLeg(i);
            }

            bow = Node("Recurve grip", arms[0].end);
            var bowParts = new List<Shape> { Oval(0,0,0,.035f,.09f,.044f,Dark) };
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 grip = V(0, sign * .055f, 0);
                Vector3 riser = V(0, sign * .24f, -.076f);
                Vector3 limb = V(0, sign * .43f, -.051f);
                Vector3 tip = BowTip(sign);
                bowParts.Add(Beam(grip, riser, .032f, .038f, Plate));
                bowParts.Add(Beam(riser, limb, .021f, .029f, Dark));
                bowParts.Add(Beam(limb, tip, .017f, .02f, Plate));
                foreach (float side in new[] { -1f, 1f })
                {
                    bowParts.Add(Beam(V(side*.026f,grip.y,grip.z), V(side*.026f,riser.y,riser.z), .009f, .015f, Violet));
                    bowParts.Add(Beam(V(side*.017f,riser.y,riser.z), V(side*.017f,limb.y,limb.z), .006f, .012f, Buckle));
                }
            }
            Paint(bow, bowParts.ToArray());

            stringLine = Node("Tensioned string", model).gameObject.AddComponent<LineRenderer>();
            stringLine.useWorldSpace = false;
            stringLine.positionCount = 3;
            stringLine.widthMultiplier = .008f;
            stringLine.sharedMaterial = stringMaterial;
            stringLine.startColor = stringLine.endColor = new Color(.87f, .78f, .98f);

            arrow = Node("Nocked arrow", model);
            Paint(arrow,
                Beam(Vector3.zero, V(0,0,.77f), .009f, .009f, Linen),
                Oval(0,0,.78f,.022f,.018f,.049f,Violet),
                Oval(0,0,.063f,.034f,.009f,.046f,Violet));
        }

        static Vector3 BowTip(float sign) => V(0, sign * .54f, -.115f);

        readonly struct Limb
        {
            public readonly Transform upper, lower, end;
            public Limb(Transform upper, Transform lower, Transform end)
            { this.upper = upper; this.lower = lower; this.end = end; }
        }

        Limb MakeArm(int index)
        {
            var upper = Node("Upper arm " + index, model);
            var lower = Node("Forearm " + index, model);
            var hand = Node("Glove " + index, model);
            Paint(upper,
                Oval(0,.143f,0,.063f,.167f,.063f,Suit),
                Oval(0,.051f,-.013f,.086f,.091f,.081f,Plate),
                Oval(0,.064f,-.078f,.054f,.035f,.016f,Plate),
                Oval(0,.232f,0,.066f,.024f,.066f,Strap));
            Paint(lower,
                Oval(0,.135f,0,.056f,.145f,.055f,Dark),
                Oval(0,.112f,-.042f,.056f,.105f,.037f,Plate),
                Oval(0,.23f,0,.055f,.026f,.055f,Strap),
                Oval(0,.232f,-.052f,.024f,.014f,.012f,Buckle));
            Paint(hand, Oval(0,0,0,.044f,.069f,.043f,Dark), Oval(0,.015f,-.036f,.032f,.029f,.012f,Plate));
            return new Limb(upper, lower, hand);
        }

        Limb MakeLeg(int index)
        {
            var upper = Node("Thigh " + index, model);
            var lower = Node("Shin " + index, model);
            var boot = Node("Boot " + index, model);
            Paint(upper,
                Oval(0,.19f,0,.096f,.235f,.099f,Suit),
                Oval(0,.299f,-.074f,.072f,.114f,.032f,Plate),
                Oval(index == 0 ? -.073f : .073f,.296f,-.039f,.021f,.123f,.018f,Violet),
                Oval(0,.108f,0,.096f,.034f,.101f,Strap),
                Oval(0,.108f,-.098f,.025f,.022f,.012f,Buckle));
            Paint(lower,
                Oval(0,.198f,0,.071f,.216f,.069f,Dark),
                Oval(0,.086f,-.064f,.073f,.092f,.043f,Plate),
                Oval(0,.208f,-.055f,.047f,.132f,.035f,Suit),
                Oval(index == 0 ? -.060f : .060f,.216f,-.012f,.016f,.134f,.019f,Violet),
                Oval(0,.359f,0,.07f,.038f,.067f,Strap),
                Oval(0,.359f,-.066f,.024f,.020f,.012f,Buckle));
            Paint(boot,
                Oval(0,-.009f,-.042f,.073f,.073f,.138f,Dark),
                Oval(0,.004f,-.108f,.07f,.049f,.078f,Plate),
                Oval(0,-.053f,-.055f,.076f,.024f,.134f,Dark));
            return new Limb(upper, lower, boot);
        }

        public void Render(Vector2 heading, bool moving, bool dashing, float drawAmount, float dt)
        {
            bool loose = drawAmount < 0;
            if (loose) draw = -drawAmount;
            else draw = Mathf.MoveTowards(draw, drawAmount, dt * (drawAmount > 0 ? 13 : 6));
            gait = Mathf.MoveTowards(gait, moving ? 1 : 0, dt * 8);
            stride = Mathf.Repeat(stride + dt * (dashing ? 3.6f : 2.15f) * gait, 1);
            float targetYaw = Mathf.Atan2(-heading.x, heading.y) * Mathf.Rad2Deg;
            yaw = !shown || loose || drawAmount > 0 ? targetYaw : Mathf.MoveTowardsAngle(yaw, targetYaw, dt * 840);
            model.localRotation = Quaternion.Euler(0, yaw, 0);

            float bob = Mathf.Cos(stride * Mathf.PI * 4) * .026f * gait;
            float breath = Mathf.Sin(Time.time * 3) * .01f;
            hips.localPosition = V(0, .901f + bob + breath - (dashing ? .10f : 0), 0);
            torso.localRotation = Quaternion.Euler(dashing ? -24 : -4 * gait,
                Mathf.Sin(stride * Mathf.PI * 2) * 10 * gait * (1 - draw) + draw * 19, 0);
            head.localRotation = Quaternion.Euler(2, -draw * 15, 0);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                float step = Mathf.Repeat(stride + i * .5f, 1);
                bool planted = step < .56f;
                float travel = planted ? step / .56f : (step - .56f) / .44f;
                float reach = (dashing ? .38f : .225f) * gait;
                float footZ = (planted ? Mathf.Lerp(-reach, reach, travel) : Mathf.Lerp(reach, -reach, travel))
                    + side * draw * .085f;
                float footY = .078f + (planted ? 0 : Mathf.Sin(travel * Mathf.PI) * .18f * gait);
                Solve(legs[i], hips.localPosition + V(side * .113f, -.015f, 0),
                    V(side * (.118f + draw * .043f), footY, footZ), V(0,0,-1), .448f, .419f);
                legs[i].end.localRotation = Quaternion.Euler(planted ? 0 : Mathf.Sin(travel * Mathf.PI * 2) * 21 * gait, side * 5, 0);

                Vector3 shoulder = InModel(torso.TransformPoint(V(side * .196f, .331f, 0)));
                Vector3 relaxed = V(side * .265f, .722f + bob, (i == 0 ? -.15f : .015f) - footZ * .47f);
                Vector3 aiming = i == 0 ? V(-.203f, 1.243f, -.497f) :
                    Vector3.Lerp(V(-.13f, 1.235f, -.425f), V(.031f,1.375f,-.131f), draw);
                if (loose && i == 1) aiming += V(.13f, .025f, .12f);
                Solve(arms[i], shoulder, Vector3.Lerp(relaxed, aiming, draw),
                    V(side * .6f, -1, .4f), .29f, .273f);
                arms[i].end.localRotation = Quaternion.identity;
            }

            bow.localRotation = Quaternion.Euler(Mathf.Lerp(18, 0, draw), 0, Mathf.Lerp(-17, 0, draw));
            Vector3 high = InModel(bow.TransformPoint(BowTip(1)));
            Vector3 low = InModel(bow.TransformPoint(BowTip(-1)));
            Vector3 nock = (high + low) / 2;
            if (!loose) nock = Vector3.Lerp(nock, arms[1].end.localPosition, draw);
            stringLine.SetPosition(0, high);
            stringLine.SetPosition(1, nock);
            stringLine.SetPosition(2, low);
            arrow.gameObject.SetActive(drawAmount > .18f);
            arrow.localPosition = nock;
            Vector3 direction = arms[0].end.localPosition - nock + V(0,0,-.12f);
            arrow.localRotation = Quaternion.LookRotation(direction);
            camera.Render();
            shown = true;
        }

        Vector3 InModel(Vector3 point) => model.InverseTransformPoint(point);

        // Solve the elbow or knee with the pole choosing its bend plane.
        static void Solve(Limb limb, Vector3 start, Vector3 end, Vector3 pole, float upper, float lower)
        {
            Vector3 axis = (end - start).normalized;
            float distance = Mathf.Clamp(Vector3.Distance(end, start), .04f, upper + lower - .002f);
            Vector3 bend = Vector3.ProjectOnPlane(pole, axis).normalized;
            float along = (upper * upper + distance * distance - lower * lower) / (2 * distance);
            Vector3 joint = start + axis * along + bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            end = start + axis * distance;
            limb.upper.SetLocalPositionAndRotation(start, Quaternion.FromToRotation(Vector3.up, joint - start));
            limb.lower.SetLocalPositionAndRotation(joint, Quaternion.FromToRotation(Vector3.up, end - joint));
            limb.end.localPosition = end;
        }

        public bool Draw(Vector2 feet, float height)
        {
            if (!shown || !image.IsCreated()) return false;
            Vector3 pivot = camera.WorldToViewportPoint(model.position);
            float size = height * (camera.orthographicSize * 2 / BodyHeight);
            GUI.DrawTexture(new Rect(feet.x - size * pivot.x, feet.y - size * (1 - pivot.y), size, size), image);
            return true;
        }

        public void Dispose()
        {
            Object.Destroy(stage);
            Object.Destroy(material);
            Object.Destroy(stringMaterial);
            foreach (var mesh in meshes) Object.Destroy(mesh);
            image.Release();
            Object.Destroy(image);
        }

        static Transform Node(string name, Transform parent)
        {
            var node = new GameObject(name) { layer = Layer };
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        readonly struct Shape
        {
            public readonly Vector3 center, radii;
            public readonly Quaternion orientation;
            public readonly Color color;
            public Shape(Vector3 center, Vector3 radii, Quaternion orientation, Color color)
            { this.center = center; this.radii = radii; this.orientation = orientation; this.color = color; }
        }

        static Shape Oval(float x,float y,float z,float rx,float ry,float rz,Color color,float angle = 0)
            => new(V(x,y,z), V(rx,ry,rz), Quaternion.Euler(0,0,angle), color);

        static Shape Beam(Vector3 a, Vector3 b, float width, float depth, Color color)
            => new((a+b)/2,V(width,Vector3.Distance(a,b)/2 + .018f,depth),
                Quaternion.FromToRotation(Vector3.up,b-a),color);

        // Bake the painted panels for each joint into one low-poly mesh.
        void Paint(Transform bone, params Shape[] shapes)
        {
            const int Rings = 10, Sides = 16;
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var surface = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var shape in shapes)
            {
                float paintType = shape.color == Linen || shape.color == HairShadow ? 1 :
                    shape.color == Suit || shape.color == Plate ? 2 :
                    shape.color == Strap || shape.color == Buckle ? 3 : 0;
                int start = vertices.Count;
                for (int ring = 0; ring <= Rings; ring++)
                {
                    float lat = ring * Mathf.PI / Rings;
                    for (int side = 0; side <= Sides; side++)
                    {
                        float lon = side * 2 * Mathf.PI / Sides;
                        Vector3 sphere = V(Mathf.Sin(lat) * Mathf.Cos(lon), Mathf.Cos(lat), Mathf.Sin(lat) * Mathf.Sin(lon));
                        vertices.Add(shape.center + shape.orientation * Vector3.Scale(sphere, shape.radii));
                        normals.Add(shape.orientation * V(sphere.x / shape.radii.x, sphere.y / shape.radii.y,
                            sphere.z / shape.radii.z).normalized);
                        colors.Add(shape.color);
                        surface.Add(V((float)side / Sides, (float)ring / Rings, paintType));
                        if (ring == Rings || side == Sides) continue;
                        int here = start + ring * (Sides + 1) + side;
                        int next = here + Sides + 1;
                        triangles.Add(here); triangles.Add(here + 1); triangles.Add(next);
                        triangles.Add(here + 1); triangles.Add(next + 1); triangles.Add(next);
                    }
                }
            }
            var mesh = new Mesh { name = bone.name + " painted mesh" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, surface);
            mesh.SetTriangles(triangles, 0);
            meshes.Add(mesh);
            bone.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = bone.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
