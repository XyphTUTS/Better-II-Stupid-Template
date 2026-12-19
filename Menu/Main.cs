using BepInEx;
using GorillaLocomotion;
using HarmonyLib;
using StupidTemplate.Classes;
using StupidTemplate.Notifications;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using static StupidTemplate.Menu.Buttons;
using static StupidTemplate.Settings;

/*
 * Hello, current and future developers!
 * This is ii's Stupid Template, a base mod menu template for Gorilla Tag.
 *
 * Comments are placed around the code showing you how certain classes work, such as the settings, buttons, and notifications.
 *
 * If you need help with the template, you may join my Discord server: https://discord.gg/iidk
 * It's full of talented developers that can show you the way and how things work.
 *
 * If you want to support my, check out my Patreon: https://patreon.com/iiDk
 * Any support is appreciated, and it helps me make more free content for you all!
 *
 * Thank you, and enjoy the template!
 */

namespace StupidTemplate.Menu
{
    [HarmonyPatch(typeof(GTPlayer), "LateUpdate")]
    public class Main : MonoBehaviour
    {
        // Constant
        public static void Prefix()
        {
            // Initialize Menu
            try
            {
                bool toOpen = (!rightHanded && ControllerInputPoller.instance.leftControllerSecondaryButton) || (rightHanded && ControllerInputPoller.instance.rightControllerSecondaryButton);
                bool keyboardOpen = UnityInput.Current.GetKey(keyboardButton);

                if (menu == null)
                {
                    if (toOpen || keyboardOpen)
                    {
                        CreateMenu();
                        RecenterMenu(rightHanded, keyboardOpen);
                        if (reference == null)
                            CreateReference(rightHanded);
                    }
                }
                else
                {
                    if (toOpen || keyboardOpen)
                        RecenterMenu(rightHanded, keyboardOpen);
                    else
                    {
                        GameObject.Find("Shoulder Camera").transform.Find("CM vcam1").gameObject.SetActive(true);

                        Rigidbody comp = menu.AddComponent(typeof(Rigidbody)) as Rigidbody;
                        comp.linearVelocity = (rightHanded ? GTPlayer.Instance.LeftHand.velocityTracker : GTPlayer.Instance.RightHand.velocityTracker).GetAverageVelocity(true, 0);

                        Destroy(menu, 2f);
                        menu = null;

                        Destroy(reference);
                        reference = null;
                    }
                }
            }
            catch (Exception exc)
            {
                Debug.LogError(string.Format("{0} // Error initializing at {1}: {2}", PluginInfo.Name, exc.StackTrace, exc.Message));
            }

            // Constant
            try
            {
                // Pre-Execution
                if (fpsObject != null)
                    fpsObject.text = "FPS: " + Mathf.Ceil(1f / Time.unscaledDeltaTime).ToString();

                // Execute Enabled Mods
                foreach (ButtonInfo button in buttons
                    .SelectMany(list => list)
                    .Where(button => button.enabled && button.method != null))
                {
                    try
                    {
                        button.method.Invoke();
                    }
                    catch (Exception exc)
                    {
                        Debug.LogError(string.Format("{0} // Error with mod {1} at {2}: {3}", PluginInfo.Name, button.buttonText, exc.StackTrace, exc.Message));
                    }
                }
            }
            catch (Exception exc)
            {
                Debug.LogError(string.Format("{0} // Error with executing mods at {1}: {2}", PluginInfo.Name, exc.StackTrace, exc.Message));
            }
        }

        // Look of the menu
        // Everything is laid out in pixels of the reference picture: the panel runs from x 140 to 446 and y 110 to 600.
        private const float PixelSize = 0.00088f;   // metres per picture pixel. Raise it to make the whole menu bigger.
        private const float CenterX = 293f;         // centre of the panel in picture pixels
        private const float CenterY = 355f;
        private const float PanelHeight = 490f;
        private const float HandGap = 0.08f;        // how far the bottom edge of the menu sits past your hand, in metres. 0 puts it back on the hand.
        private const float TextDepth = 0.0605f;    // text sits just in front of the shapes
        private const string MenuVersion = "v6.0";

        private const float BorderDepth = 0.49f;
        private const float PanelDepth = 0.5f;

        private static readonly Color BorderColor = new Color32(0, 170, 255, 255);
        private static readonly Color PanelColor = new Color32(6, 6, 6, 255);
        private static readonly Color ButtonColor = new Color32(30, 30, 30, 255);
        private static readonly Color ActiveButtonColor = new Color32(0, 72, 104, 255);
        private static readonly Color RowOnColor = new Color32(0, 34, 50, 255);
        private static readonly Color LineColor = new Color32(38, 38, 38, 255);
        private static readonly Color AccentColor = new Color32(0, 205, 255, 255);
        private static readonly Color AccentBlue = new Color32(40, 120, 255, 255);
        private static readonly Color TextColor = new Color32(228, 228, 228, 255);
        private static readonly Color DimColor = new Color32(110, 110, 110, 255);
        private static readonly Color OffTrackColor = new Color32(62, 62, 62, 255);
        private static readonly Color IconColor = Color.white;

        // Seven rows normally, four when the keyboard takes up room in search mode
        private static int RowsPerPage => isSearching ? 4 : 7;

        // Functions
        public static void CreateMenu()
        {
            // Menu Holder. Its width and height scale are 1, so everything inside is measured in metres.
            menu = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(menu.GetComponent<Rigidbody>());
            Destroy(menu.GetComponent<BoxCollider>());
            Destroy(menu.GetComponent<Renderer>());
            menu.transform.localScale = new Vector3(0.1f, 1f, 1f);

            // Canvas
            canvasObject = new GameObject();
            canvasObject.transform.parent = menu.transform;
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            CanvasScaler canvasScaler = canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasScaler.dynamicPixelsPerUnit = 1000f;

            BuildMenu();
        }

        private static void BuildMenu()
        {
            // Outline and background
            Box(140, 110, 446, 600, BorderDepth, BorderColor, 17);
            menuBackground = Box(143, 113, 443, 597, PanelDepth, PanelColor, 14);

            // Header: title on the left, disconnect and search buttons on the right
            Label(Rich(PluginInfo.Name, AccentColor) + " " + Rich(MenuVersion, AccentBlue), 157, 126, 345, 160, TextColor, TextAnchor.MiddleLeft);
            if (fpsCounter)
                fpsObject = Label("FPS", 158, 158, 300, 170, DimColor, TextAnchor.MiddleLeft, FontStyle.Normal);

            if (disconnectButton)
            {
                Box(358, 127, 392, 161, 0.555f, ButtonColor, 17, "Disconnect");
                PlugIcon(375, 144);
            }
            Box(396, 127, 430, 161, 0.555f, isSearching ? ActiveButtonColor : ButtonColor, 17, "Menu:Search");
            SearchIcon(413, 144);

            Box(148, 170, 438, 172, 0.55f, LineColor, 1);

            // Search field and keyboard
            if (isSearching)
            {
                Box(148, 180, 438, 214, 0.555f, ButtonColor, 12);
                if (searchQuery.Length > 0)
                    Label(searchQuery + "_", 162, 186, 424, 208, TextColor, TextAnchor.MiddleLeft);
                else
                    Label("Search", 162, 186, 424, 208, DimColor, TextAnchor.MiddleLeft);
                CreateKeyboard();
            }

            // Rows
            ButtonInfo[] visible = GetVisibleButtons();
            int pageCount = Math.Max(1, (visible.Length + RowsPerPage - 1) / RowsPerPage);
            pageNumber = Mathf.Clamp(pageNumber, 0, pageCount - 1);

            float firstRow = isSearching ? 360f : 203f;
            float rowPitch = isSearching ? 44f : 49.2f;
            float rowHeight = isSearching ? 40f : 44f;

            ButtonInfo[] activeButtons = visible.Skip(pageNumber * RowsPerPage).Take(RowsPerPage).ToArray();
            for (int i = 0; i < activeButtons.Length; i++)
                CreateButton(firstRow + i * rowPitch, rowHeight, activeButtons[i]);

            if (isSearching && searchQuery.Length > 0 && visible.Length == 0)
                Label("No results", 148, 340, 438, 380, DimColor, TextAnchor.MiddleCenter);

            // Bottom bar: previous, home, next
            Box(148, 528, 438, 530, 0.55f, LineColor, 1);

            Box(152, 541, 238, 589, 0.555f, ButtonColor, 14, "PreviousPage");
            Label("<", 152, 551, 238, 579, TextColor, TextAnchor.MiddleCenter);

            Box(243, 541, 343, 589, 0.555f, ButtonColor, 14, "Menu:Home");
            HomeIcon(293, 565);

            Box(348, 541, 434, 589, 0.555f, ButtonColor, 14, "NextPage");
            Label(">", 348, 551, 434, 579, TextColor, TextAnchor.MiddleCenter);
        }

        // One row of the list. Folders show an arrow, toggles show a switch.
        public static void CreateButton(float centerY, float height, ButtonInfo method)
        {
            float top = centerY - height / 2f;
            float bottom = centerY + height / 2f;
            string label = method.overlapText ?? method.buttonText;
            bool on = method.isTogglable && method.enabled;

            Box(147, top, 439, bottom, 0.555f, on ? RowOnColor : PanelColor, 10, method.buttonText);

            if (method.isTogglable)
            {
                Label(label, 160, centerY - 13, 385, centerY + 13, on ? AccentColor : TextColor, TextAnchor.MiddleLeft);

                // Switch
                Box(398, centerY - 8, 428, centerY + 8, 0.57f, on ? AccentColor : OffTrackColor, 8);
                float knob = on ? 414f : 400f;
                Box(knob, centerY - 6, knob + 12, centerY + 6, 0.575f, Color.white, 6);
            }
            else
            {
                Label(label, 160, centerY - 13, 392, centerY + 13, TextColor, TextAnchor.MiddleLeft);
                Label(">", 396, centerY - 13, 428, centerY + 13, TextColor, TextAnchor.MiddleRight);
            }
        }

        private static void CreateKeyboard()
        {
            string[] rows = { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM<" };
            for (int row = 0; row < rows.Length; row++)
            {
                for (int i = 0; i < rows[row].Length; i++)
                {
                    string key = rows[row][i].ToString();
                    float x = CenterX + (i - (rows[row].Length - 1) / 2f) * 28.6f;
                    float y = 238f + row * 36f;
                    Box(x - 13, y - 15, x + 13, y + 15, 0.555f, ButtonColor, 7, "Key:" + key);
                    Label(key, x - 13, y - 10, x + 13, y + 10, TextColor, TextAnchor.MiddleCenter);
                }
            }
        }

        // Icons. The font has no icon glyphs, so they are drawn from shapes.
        private static void PlugIcon(float cx, float cy)
        {
            // Drawn along a diagonal: t runs toward the top right, s runs across it
            Action<float, float, float, float, float> part = (t, s, length, width, radius) =>
            {
                float x = cx + (t + s) * 0.7071f;
                float y = cy + (s - t) * 0.7071f;
                Box(x - length / 2f, y - width / 2f, x + length / 2f, y + width / 2f, 0.57f, IconColor, radius, null, -45f);
            };
            part(0f, 0f, 10f, 11f, 5f);     // body, fully round
            part(8.5f, -3f, 7f, 2.4f, 1f);  // prongs
            part(8.5f, 3f, 7f, 2.4f, 1f);
            part(-8f, 0f, 9f, 2.6f, 1.3f);  // cable
        }

        private static void SearchIcon(float cx, float cy)
        {
            Color back = isSearching ? ActiveButtonColor : ButtonColor;
            float rx = cx - 2.5f, ry = cy - 2.5f;

            // Ring
            Box(rx - 7.5f, ry - 7.5f, rx + 7.5f, ry + 7.5f, 0.57f, IconColor, 7.5f);
            Box(rx - 4.7f, ry - 4.7f, rx + 4.7f, ry + 4.7f, 0.575f, back, 4.7f);

            // Handle
            float hx = rx + 8.27f, hy = ry + 8.27f;
            Box(hx - 4.5f, hy - 1.5f, hx + 4.5f, hy + 1.5f, 0.572f, IconColor, 1.5f, null, 45f);
        }

        private static void HomeIcon(float cx, float cy)
        {
            Triangle(cx - 14, cy - 14, cx + 14, cy, 0.57f, IconColor);
            Box(cx - 9.5f, cy - 2f, cx + 9.5f, cy + 14f, 0.572f, IconColor, 2f);
            Box(cx - 3f, cy + 3f, cx + 3.5f, cy + 14f, 0.575f, ButtonColor, 1.5f);
        }

        // Drawing helpers. All positions are picture pixels: left, top, right, bottom.
        private static string Rich(string content, Color color)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">" + content + "</color>";
        }

        // A flat rounded box. Give it an id to make it pressable. Angle turns it clockwise around its centre.
        private static GameObject Box(float left, float top, float right, float bottom, float depth, Color color, float radius, string id = null, float angle = 0f)
        {
            return Place(left, top, right, bottom, depth, color, GetRoundedMesh(right - left, bottom - top, radius), id, angle);
        }

        private static GameObject Triangle(float left, float top, float right, float bottom, float depth, Color color)
        {
            return Place(left, top, right, bottom, depth, color, GetTriangleMesh(), null, 0f);
        }

        private static GameObject Place(float left, float top, float right, float bottom, float depth, Color color, Mesh mesh, string id, float angle)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.parent = menu.transform;
            box.transform.localRotation = Quaternion.Euler(angle, 0f, 0f);
            box.transform.localScale = new Vector3(0.016f, (right - left) * PixelSize, (bottom - top) * PixelSize);
            box.transform.localPosition = new Vector3(depth, (CenterX - (left + right) / 2f) * PixelSize, (CenterY - (top + bottom) / 2f) * PixelSize);

            // Swap the cube for a flat shape. Higher layers draw later, and all of them draw before the text (3000).
            box.GetComponent<MeshFilter>().sharedMesh = mesh;
            Renderer renderer = box.GetComponent<Renderer>();
            renderer.sharedMaterial = GetMaterial(2900 + Mathf.RoundToInt((depth - BorderDepth) * 1000f), color);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            BoxCollider collider = box.GetComponent<BoxCollider>();
            if (id == null)
                Destroy(collider);
            else
            {
                if (!UnityInput.Current.GetKey(keyboardButton))
                    box.layer = 2;
                collider.isTrigger = true;
                collider.size = new Vector3(6f, 1f, 1f); // deeper than it looks, so it is easy to touch
                box.AddComponent<Classes.Button>().relatedText = id;
            }
            return box;
        }

        private static Text Label(string content, float left, float top, float right, float bottom, Color color, TextAnchor anchor, FontStyle style = FontStyle.Bold)
        {
            Text text = new GameObject
            {
                transform =
                {
                    parent = canvasObject.transform
                }
            }.AddComponent<Text>();
            text.font = currentFont;
            text.text = content;
            text.fontSize = 1;
            text.color = color;
            text.supportRichText = true;
            text.fontStyle = style;
            text.alignment = anchor;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 0;
            RectTransform rect = text.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2((right - left) * PixelSize, (bottom - top) * PixelSize);
            rect.localPosition = new Vector3(TextDepth, (CenterX - (left + right) / 2f) * PixelSize, (CenterY - (top + bottom) / 2f) * PixelSize);
            rect.rotation = Quaternion.Euler(new Vector3(180f, 90f, 90f));
            return text;
        }

        // Shapes and materials are cached so reopening the menu does not leak memory
        private static readonly Dictionary<(float, float, float), Mesh> meshes = new Dictionary<(float, float, float), Mesh>();
        private static readonly Dictionary<(int, Color), Material> materials = new Dictionary<(int, Color), Material>();
        private static Mesh triangleMesh;

        private static Material GetMaterial(int queue, Color color)
        {
            var key = (queue, color);
            if (!materials.TryGetValue(key, out Material material) || material == null)
            {
                material = new Material(Shader.Find("GUI/Text Shader")) { color = color, renderQueue = queue };
                materials[key] = material;
            }
            return material;
        }

        private static Mesh GetRoundedMesh(float width, float height, float radius)
        {
            var key = (width, height, radius);
            if (!meshes.TryGetValue(key, out Mesh mesh) || mesh == null)
            {
                mesh = RoundedMesh(width, height, radius);
                meshes[key] = mesh;
            }
            return mesh;
        }

        private static Mesh GetTriangleMesh()
        {
            if (triangleMesh == null)
            {
                triangleMesh = new Mesh();
                triangleMesh.SetVertices(new List<Vector3>
                {
                    new Vector3(0.5f, 0f, 0.5f),        // top
                    new Vector3(0.5f, 0.5f, -0.5f),     // bottom left
                    new Vector3(0.5f, -0.5f, -0.5f)     // bottom right
                });
                triangleMesh.SetColors(new List<Color> { Color.white, Color.white, Color.white });
                triangleMesh.SetTriangles(new List<int> { 0, 2, 1 }, 0);
            }
            return triangleMesh;
        }

        private static Mesh RoundedMesh(float width, float height, float radius)
        {
            const int corner = 10, middle = 24, columns = 24;
            radius = Mathf.Min(radius, width / 2f, height / 2f);

            // Rows from top to bottom, packed closer together in the corners
            List<float> rows = new List<float>();
            for (int i = 0; i <= corner; i++)
                rows.Add(radius * (1f - Mathf.Cos(i * Mathf.PI / 2f / corner)));
            for (int i = 1; i < middle; i++)
                rows.Add(radius + (height - 2f * radius) * i / middle);
            for (int i = corner; i >= 0; i--)
                rows.Add(height - radius * (1f - Mathf.Cos(i * Mathf.PI / 2f / corner)));

            List<Vector3> vertices = new List<Vector3>();
            List<Color> colors = new List<Color>();
            List<int> triangles = new List<int>();

            for (int r = 0; r < rows.Count; r++)
            {
                float fromEdge = Mathf.Min(rows[r], height - rows[r]);
                float inset = 0f;
                if (fromEdge < radius)
                    inset = radius - Mathf.Sqrt(Mathf.Max(0f, radius * radius - (radius - fromEdge) * (radius - fromEdge)));

                for (int c = 0; c <= columns; c++)
                {
                    float x = inset + (width - 2f * inset) * c / columns;
                    vertices.Add(new Vector3(0.5f, 0.5f - x / width, 0.5f - rows[r] / height));
                    colors.Add(Color.white);

                    if (r > 0 && c > 0)
                    {
                        int current = r * (columns + 1) + c;
                        int above = current - (columns + 1);
                        triangles.AddRange(new[] { above - 1, above, current, above - 1, current, current - 1 });
                    }
                }
            }

            Mesh mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }

        private static ButtonInfo[] GetVisibleButtons()
        {
            if (!isSearching)
                return buttons[currentCategory];

            if (searchQuery.Length == 0)
                return new ButtonInfo[0];

            return buttons
                .SelectMany(list => list)
                .Where(button => (button.overlapText ?? button.buttonText).IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0)
                .GroupBy(button => button.buttonText)
                .Select(group => group.First())
                .ToArray();
        }

        public static void RecreateMenu()
        {
            if (menu != null)
            {
                Destroy(menu);
                menu = null;

                CreateMenu();
                RecenterMenu(rightHanded, UnityInput.Current.GetKey(keyboardButton));
            }
        }

        public static void RecenterMenu(bool isRightHanded, bool isKeyboardCondition)
        {
            if (!isKeyboardCondition)
            {
                if (!isRightHanded)
                {
                    menu.transform.position = GorillaTagger.Instance.leftHandTransform.position;
                    menu.transform.rotation = GorillaTagger.Instance.leftHandTransform.rotation;
                }
                else
                {
                    menu.transform.position = GorillaTagger.Instance.rightHandTransform.position;
                    Vector3 rotation = GorillaTagger.Instance.rightHandTransform.rotation.eulerAngles;
                    rotation += new Vector3(0f, 0f, 180f);
                    menu.transform.rotation = Quaternion.Euler(rotation);
                }

                // Push the panel out along the fingers so it clears the hand
                menu.transform.position += menu.transform.forward * (PanelHeight * PixelSize / 2f + HandGap);
            }
            else
            {
                try
                {
                    TPC = GameObject.Find("Player Objects/Third Person Camera/Shoulder Camera").GetComponent<Camera>();
                }
                catch { }

                GameObject.Find("Shoulder Camera").transform.Find("CM vcam1").gameObject.SetActive(false);

                if (TPC != null)
                {
                    TPC.transform.position = new Vector3(-999f, -999f, -999f);
                    TPC.transform.rotation = Quaternion.identity;
                    GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bg.transform.localScale = new Vector3(10f, 10f, 0.01f);
                    bg.transform.transform.position = TPC.transform.position + TPC.transform.forward;
                    Color realcolor = backgroundColor.GetCurrentColor();
                    bg.GetComponent<Renderer>().material.color = new Color32((byte)(realcolor.r * 50), (byte)(realcolor.g * 50), (byte)(realcolor.b * 50), 255);
                    Destroy(bg, 0.05f);
                    menu.transform.parent = TPC.transform;
                    menu.transform.position = TPC.transform.position + (TPC.transform.forward * 0.5f) + (TPC.transform.up * -0.02f);
                    menu.transform.rotation = TPC.transform.rotation * Quaternion.Euler(-90f, 90f, 0f);

                    if (reference != null)
                    {
                        if (Mouse.current.leftButton.isPressed)
                        {
                            Ray ray = TPC.ScreenPointToRay(Mouse.current.position.ReadValue());
                            bool hitButton = Physics.Raycast(ray, out RaycastHit hit, 100);
                            if (hitButton)
                            {
                                Classes.Button collide = hit.transform.gameObject.GetComponent<Classes.Button>();
                                collide?.OnTriggerEnter(buttonCollider);
                            }
                        }
                        else
                            reference.transform.position = new Vector3(999f, -999f, -999f);
                    }
                }
            }
        }

        // The menu dot (pointer ball). It uses the same unlit shader as the menu shapes but draws
        // at render queue 4000, so it is always drawn after the menu and stays visible on top of it.
        public static void CreateReference(bool isRightHanded)
        {
            reference = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            reference.transform.parent = isRightHanded ? GorillaTagger.Instance.leftHandTransform : GorillaTagger.Instance.rightHandTransform;
            reference.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            reference.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            buttonCollider = reference.GetComponent<SphereCollider>();

            // Order matters: shader first, then color, then render queue
            Renderer renderer = reference.GetComponent<Renderer>();
            renderer.material.shader = Shader.Find("GUI/Text Shader");
            renderer.material.color = Color.white;
            renderer.material.renderQueue = 4000;
        }

        public static void Toggle(string buttonText)
        {
            if (buttonText == "Menu:Home")
            {
                currentCategory = 0;
                RecreateMenu();
                return;
            }
            if (buttonText == "Menu:Search")
            {
                isSearching = !isSearching;
                searchQuery = "";
                pageNumber = 0;
                RecreateMenu();
                return;
            }
            if (buttonText.StartsWith("Key:"))
            {
                string key = buttonText.Substring(4);
                if (key != "<")
                {
                    if (searchQuery.Length < 16)
                        searchQuery += key;
                }
                else if (searchQuery.Length > 0)
                    searchQuery = searchQuery.Substring(0, searchQuery.Length - 1);

                pageNumber = 0;
                RecreateMenu();
                return;
            }

            int lastPage = Math.Max(0, (GetVisibleButtons().Length - 1) / RowsPerPage);
            if (buttonText == "PreviousPage")
            {
                pageNumber--;
                if (pageNumber < 0)
                    pageNumber = lastPage;
            }
            else
            {
                if (buttonText == "NextPage")
                {
                    pageNumber++;
                    if (pageNumber > lastPage)
                        pageNumber = 0;
                }
                else
                {
                    ButtonInfo target = GetIndex(buttonText);
                    if (target != null)
                    {
                        if (target.isTogglable)
                        {
                            target.enabled = !target.enabled;
                            if (target.enabled)
                            {
                                NotifiLib.SendNotification("<color=grey>[</color><color=green>ENABLE</color><color=grey>]</color> " + target.toolTip);
                                if (target.enableMethod != null)
                                    try { target.enableMethod.Invoke(); } catch { }
                            }
                            else
                            {
                                NotifiLib.SendNotification("<color=grey>[</color><color=red>DISABLE</color><color=grey>]</color> " + target.toolTip);
                                if (target.disableMethod != null)
                                    try { target.disableMethod.Invoke(); } catch { }
                            }
                        }
                        else
                        {
                            NotifiLib.SendNotification("<color=grey>[</color><color=green>ENABLE</color><color=grey>]</color> " + target.toolTip);
                            if (target.method != null)
                                try { target.method.Invoke(); } catch { }
                        }
                    }
                    else
                        Debug.LogError(buttonText + " does not exist");
                }
            }
            RecreateMenu();
        }

        private static readonly Dictionary<string, (int Category, int Index)> cacheGetIndex = new Dictionary<string, (int Category, int Index)>(); // Looping through 800 elements is not a light task :/
        public static ButtonInfo GetIndex(string buttonText)
        {
            if (buttonText == null)
                return null;

            if (cacheGetIndex.ContainsKey(buttonText))
            {
                var CacheData = cacheGetIndex[buttonText];
                try
                {
                    if (buttons[CacheData.Category][CacheData.Index].buttonText == buttonText)
                        return buttons[CacheData.Category][CacheData.Index];
                }
                catch { cacheGetIndex.Remove(buttonText); }
            }

            int categoryIndex = 0;
            foreach (ButtonInfo[] buttons in buttons)
            {
                int buttonIndex = 0;
                foreach (ButtonInfo button in buttons)
                {
                    if (button.buttonText == buttonText)
                    {
                        try
                        {
                            cacheGetIndex.Add(buttonText, (categoryIndex, buttonIndex));
                        }
                        catch
                        {
                            if (cacheGetIndex.ContainsKey(buttonText))
                                cacheGetIndex.Remove(buttonText);
                        }

                        return button;
                    }
                    buttonIndex++;
                }
                categoryIndex++;
            }

            return null;
        }

        public static Vector3 RandomVector3(float range = 1f) =>
            new Vector3(UnityEngine.Random.Range(-range, range),
                        UnityEngine.Random.Range(-range, range),
                        UnityEngine.Random.Range(-range, range));

        public static Quaternion RandomQuaternion(float range = 360f) =>
            Quaternion.Euler(UnityEngine.Random.Range(0f, range),
                        UnityEngine.Random.Range(0f, range),
                        UnityEngine.Random.Range(0f, range));

        public static Color RandomColor(byte range = 255, byte alpha = 255) =>
            new Color32((byte)UnityEngine.Random.Range(0, range),
                        (byte)UnityEngine.Random.Range(0, range),
                        (byte)UnityEngine.Random.Range(0, range),
                        alpha);

        public static (Vector3 position, Quaternion rotation, Vector3 up, Vector3 forward, Vector3 right) TrueLeftHand()
        {
            Quaternion rot = GorillaTagger.Instance.leftHandTransform.rotation * GTPlayer.Instance.LeftHand.handRotOffset;
            return (GorillaTagger.Instance.leftHandTransform.position + GorillaTagger.Instance.leftHandTransform.rotation * GTPlayer.Instance.LeftHand.handOffset, rot, rot * Vector3.up, rot * Vector3.forward, rot * Vector3.right);
        }

        public static (Vector3 position, Quaternion rotation, Vector3 up, Vector3 forward, Vector3 right) TrueRightHand()
        {
            Quaternion rot = GorillaTagger.Instance.rightHandTransform.rotation * GTPlayer.Instance.RightHand.handRotOffset;
            return (GorillaTagger.Instance.rightHandTransform.position + GorillaTagger.Instance.rightHandTransform.rotation * GTPlayer.Instance.RightHand.handOffset, rot, rot * Vector3.up, rot * Vector3.forward, rot * Vector3.right);
        }

        public static void WorldScale(GameObject obj, Vector3 targetWorldScale)
        {
            Vector3 parentScale = obj.transform.parent.lossyScale;
            obj.transform.localScale = new Vector3(
                targetWorldScale.x / parentScale.x,
                targetWorldScale.y / parentScale.y,
                targetWorldScale.z / parentScale.z
            );
        }

        public static void FixStickyColliders(GameObject platform)
        {
            Vector3[] localPositions = new Vector3[]
            {
                new Vector3(0, 1f, 0),
                new Vector3(0, -1f, 0),
                new Vector3(1f, 0, 0),
                new Vector3(-1f, 0, 0),
                new Vector3(0, 0, 1f),
                new Vector3(0, 0, -1f)
            };
            Quaternion[] localRotations = new Quaternion[]
            {
                Quaternion.Euler(90, 0, 0),
                Quaternion.Euler(-90, 0, 0),
                Quaternion.Euler(0, -90, 0),
                Quaternion.Euler(0, 90, 0),
                Quaternion.identity,
                Quaternion.Euler(0, 180, 0)
            };
            for (int i = 0; i < localPositions.Length; i++)
            {
                GameObject side = GameObject.CreatePrimitive(PrimitiveType.Cube);
                try
                {
                    if (platform.GetComponent<GorillaSurfaceOverride>() != null)
                    {
                        side.AddComponent<GorillaSurfaceOverride>().overrideIndex = platform.GetComponent<GorillaSurfaceOverride>().overrideIndex;
                    }
                }
                catch { }
                float size = 0.025f;
                side.transform.SetParent(platform.transform);
                side.transform.position = localPositions[i] * (size / 2);
                side.transform.rotation = localRotations[i];
                WorldScale(side, new Vector3(size, size, 0.01f));
                side.GetComponent<Renderer>().enabled = false;
            }
        }

        private static int? noInvisLayerMask;
        public static int NoInvisLayerMask()
        {
            noInvisLayerMask ??= ~(
                1 << LayerMask.NameToLayer("TransparentFX") |
                1 << LayerMask.NameToLayer("Ignore Raycast") |
                1 << LayerMask.NameToLayer("Zone") |
                1 << LayerMask.NameToLayer("Gorilla Trigger") |
                1 << LayerMask.NameToLayer("Gorilla Boundary") |
                1 << LayerMask.NameToLayer("GorillaCosmetics") |
                1 << LayerMask.NameToLayer("GorillaParticle"));

            return noInvisLayerMask ?? GTPlayer.Instance.locomotionEnabledLayers;
        }

        public static bool gunLocked;
        public static VRRig lockTarget;

        public static (RaycastHit Ray, GameObject NewPointer) RenderGun(int? overrideLayerMask = null)
        {
            Transform GunTransform = GorillaTagger.Instance.rightHandTransform;

            Vector3 StartPosition = GunTransform.position;
            Vector3 Direction = GunTransform.forward;

            Physics.Raycast(StartPosition + Direction / 4f, Direction, out var Ray, 512f, overrideLayerMask ?? NoInvisLayerMask());
            Vector3 EndPosition = gunLocked ? lockTarget.transform.position : Ray.point;

            if (EndPosition == Vector3.zero)
                EndPosition = StartPosition + Direction * 512f;

            if (GunPointer == null)
                GunPointer = GameObject.CreatePrimitive(PrimitiveType.Sphere);

            GunPointer.SetActive(true);
            GunPointer.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f);
            GunPointer.transform.position = EndPosition;

            Renderer PointerRenderer = GunPointer.GetComponent<Renderer>();
            PointerRenderer.material.shader = Shader.Find("GUI/Text Shader");
            PointerRenderer.material.color = gunLocked || ControllerInputPoller.TriggerFloat(XRNode.RightHand) > 0.5f ? buttonColors[1].GetCurrentColor() : buttonColors[0].GetCurrentColor();

            Destroy(GunPointer.GetComponent<Collider>());

            if (GunLine == null)
            {
                GameObject line = new GameObject("iiMenu_GunLine");
                GunLine = line.AddComponent<LineRenderer>();
            }

            GunLine.gameObject.SetActive(true);
            GunLine.material.shader = Shader.Find("GUI/Text Shader");
            GunLine.startColor = backgroundColor.GetCurrentColor();
            GunLine.endColor = backgroundColor.GetCurrentColor(0.5f);
            GunLine.startWidth = 0.025f;
            GunLine.endWidth = 0.025f;
            GunLine.positionCount = 2;
            GunLine.useWorldSpace = true;

            GunLine.SetPosition(0, StartPosition);
            GunLine.SetPosition(1, EndPosition);

            return (Ray, GunPointer);
        }

        // Variables
        // Important
        // Objects
        public static GameObject menu;
        public static GameObject menuBackground;
        public static GameObject reference;
        public static GameObject canvasObject;

        public static SphereCollider buttonCollider;
        public static Camera TPC;
        public static Text fpsObject;

        private static GameObject GunPointer;
        private static LineRenderer GunLine;

        // Data
        public static int pageNumber = 0;
        public static bool isSearching;
        public static string searchQuery = "";
        public static int _currentCategory;
        public static int currentCategory
        {
            get => _currentCategory;
            set
            {
                _currentCategory = value;
                isSearching = false;
                searchQuery = "";
                pageNumber = 0;
            }
        }
    }
}
