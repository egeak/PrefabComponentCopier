using UnityEngine;
using UnityEditor;
using UnityEditorInternal;
using System.Collections.Generic;
using System.Linq;

public class PrefabComponentCopier : EditorWindow
{
    private GameObject sourceObject;

    private List<Component> sourceComponents = new List<Component>();
    private List<bool> componentToggles = new List<bool>();

    private bool copyTag = true;
    private bool copyLayer = true;

    private List<GameObject> targetObjects = new List<GameObject>();

    private bool includeChildren = false;

    private string filterTag = "Untagged";
    private string filterName = "";

    private Vector2 componentScrollPos;
    private Vector2 targetScrollPos;

    [MenuItem("Tools/Prefab Component Copier")]
    public static void ShowWindow()
    {
        PrefabComponentCopier window = GetWindow<PrefabComponentCopier>("Prefab Component Copier");
        window.minSize = new Vector2(400, 600);
        window.Show();
    }

    private void OnGUI()
    {
        GUILayout.Space(5);
        EditorGUILayout.LabelField("Prefab Component Copier", EditorStyles.boldLabel);
        DrawSeparator();

        DrawSourceSection();

        GUILayout.Space(5);
        DrawSeparator();

        DrawTargetSection();

        GUILayout.Space(5);
        DrawSeparator();

        DrawFilterSection();

        GUILayout.Space(5);
        DrawSeparator();

        DrawOptionsSection();

        GUILayout.Space(10);

        DrawActionButtons();
    }

    private void DrawSourceSection()
    {
        EditorGUILayout.LabelField("Source Object", EditorStyles.boldLabel);

        EditorGUI.BeginChangeCheck();
        sourceObject = (GameObject)EditorGUILayout.ObjectField(
            "Source (Prefab/Object):", sourceObject, typeof(GameObject), true);

        if (EditorGUI.EndChangeCheck())
        {
            RefreshComponentList();
        }

        if (sourceObject != null && sourceComponents.Count > 0)
        {
            GUILayout.Space(5);
            EditorGUILayout.LabelField("Properties to Copy:", EditorStyles.miniBoldLabel);

            EditorGUILayout.BeginHorizontal();
            copyTag = EditorGUILayout.ToggleLeft(
                $"Tag: \"{sourceObject.tag}\"", copyTag);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            copyLayer = EditorGUILayout.ToggleLeft(
                $"Layer: \"{LayerMask.LayerToName(sourceObject.layer)}\"", copyLayer);
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(3);

            componentScrollPos = EditorGUILayout.BeginScrollView(
                componentScrollPos, GUILayout.MaxHeight(150));

            for (int i = 0; i < sourceComponents.Count; i++)
            {
                if (sourceComponents[i] == null) continue;

                string componentName = sourceComponents[i].GetType().Name;
                componentToggles[i] = EditorGUILayout.ToggleLeft(
                    componentName, componentToggles[i]);
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Select All", EditorStyles.miniButtonLeft))
            {
                for (int i = 0; i < componentToggles.Count; i++)
                    componentToggles[i] = true;
            }
            if (GUILayout.Button("Deselect All", EditorStyles.miniButtonRight))
            {
                for (int i = 0; i < componentToggles.Count; i++)
                    componentToggles[i] = false;
            }
            EditorGUILayout.EndHorizontal();
        }
        else if (sourceObject != null)
        {
            EditorGUILayout.HelpBox("No components are available to copy from this object.", MessageType.Info);
        }
    }

    private void DrawTargetSection()
    {
        EditorGUILayout.LabelField("Target Objects", EditorStyles.boldLabel);

        if (GUILayout.Button("Add Selected from Hierarchy"))
        {
            AddSelectedFromHierarchy();
        }

        GUILayout.Space(3);

        DrawDragDropArea();

        GUILayout.Space(3);

        if (targetObjects.Count > 0)
        {
            EditorGUILayout.LabelField($"Total: {targetObjects.Count} objects", EditorStyles.miniLabel);

            targetScrollPos = EditorGUILayout.BeginScrollView(
                targetScrollPos, GUILayout.MaxHeight(200));

            for (int i = targetObjects.Count - 1; i >= 0; i--)
            {
                if (targetObjects[i] == null)
                {
                    targetObjects.RemoveAt(i);
                    continue;
                }

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.ObjectField(targetObjects[i], typeof(GameObject), true);

                if (GUILayout.Button("X", GUILayout.Width(25)))
                {
                    targetObjects.RemoveAt(i);
                }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.EndScrollView();
        }
        else
        {
            EditorGUILayout.HelpBox(
                "No target objects. Select objects in the Hierarchy or drag them here.", MessageType.Info);
        }
    }

    private void DrawDragDropArea()
    {
        Rect dropArea = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
        GUI.Box(dropArea, "Drag and drop target objects here", EditorStyles.helpBox);

        Event evt = Event.current;
        if (dropArea.Contains(evt.mousePosition))
        {
            switch (evt.type)
            {
                case EventType.DragUpdated:
                    DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                    evt.Use();
                    break;

                case EventType.DragPerform:
                    DragAndDrop.AcceptDrag();
                    foreach (Object draggedObj in DragAndDrop.objectReferences)
                    {
                        GameObject go = draggedObj as GameObject;
                        if (go != null && !targetObjects.Contains(go))
                        {
                            targetObjects.Add(go);
                        }
                    }
                    evt.Use();
                    break;
            }
        }
    }

    private void DrawFilterSection()
    {
        EditorGUILayout.LabelField("Bulk Add with Filters", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        filterTag = EditorGUILayout.TagField("Tag Filter:", filterTag);
        if (GUILayout.Button("Add", GUILayout.Width(60)))
        {
            AddObjectsByTag(filterTag);
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        filterName = EditorGUILayout.TextField("Name Filter:", filterName);
        if (GUILayout.Button("Add", GUILayout.Width(60)))
        {
            AddObjectsByName(filterName);
        }
        EditorGUILayout.EndHorizontal();
    }

    private void DrawOptionsSection()
    {
        EditorGUILayout.LabelField("Options", EditorStyles.boldLabel);
        includeChildren = EditorGUILayout.ToggleLeft(
            "Apply to child objects as well", includeChildren);
    }

    private void DrawActionButtons()
    {
        EditorGUILayout.BeginHorizontal();

        GUI.backgroundColor = new Color(1f, 0.7f, 0.7f);
        if (GUILayout.Button("Clear List", GUILayout.Height(30)))
        {
            targetObjects.Clear();
        }

        GUI.backgroundColor = new Color(0.7f, 1f, 0.7f);
        GUI.enabled = sourceObject != null && targetObjects.Count > 0;
        if (GUILayout.Button("APPLY", GUILayout.Height(30)))
        {
            ApplyComponents();
        }
        GUI.enabled = true;
        GUI.backgroundColor = Color.white;

        EditorGUILayout.EndHorizontal();
    }

    private void RefreshComponentList()
    {
        sourceComponents.Clear();
        componentToggles.Clear();

        if (sourceObject == null) return;

        Component[] allComponents = sourceObject.GetComponents<Component>();

        foreach (Component comp in allComponents)
        {
            if (comp == null) continue;

            if (comp is Transform) continue;

            sourceComponents.Add(comp);
            componentToggles.Add(true);
        }
    }

    private void AddSelectedFromHierarchy()
    {
        GameObject[] selected = Selection.gameObjects;
        int addedCount = 0;

        foreach (GameObject go in selected)
        {
            if (!targetObjects.Contains(go))
            {
                targetObjects.Add(go);
                addedCount++;
            }
        }

        if (addedCount > 0)
            Debug.Log($"[Component Copier] Added {addedCount} object(s) to the target list.");
        else
            Debug.LogWarning("[Component Copier] No new objects were found. Select objects in the Hierarchy first.");
    }

    private void AddObjectsByTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return;

        try
        {
            GameObject[] found = GameObject.FindGameObjectsWithTag(tag);
            int addedCount = 0;

            foreach (GameObject go in found)
            {
                if (!targetObjects.Contains(go))
                {
                    targetObjects.Add(go);
                    addedCount++;
                }
            }
        }
        catch
        {
            Debug.LogError($"[Component Copier] The tag \"{tag}\" was not found.");
        }
    }

    private void AddObjectsByName(string nameFilter)
    {
        if (string.IsNullOrEmpty(nameFilter)) return;

        GameObject[] allObjects = FindObjectsByType<GameObject>(FindObjectsSortMode.None);
        int addedCount = 0;

        foreach (GameObject go in allObjects)
        {
            if (go.name.Contains(nameFilter) && !targetObjects.Contains(go))
            {
                targetObjects.Add(go);
                addedCount++;
            }
        }
    }

    private void ApplyComponents()
    {
        if (sourceObject == null || targetObjects.Count == 0) return;

        int totalProcessed = 0;
        int componentsCopied = 0;


        List<GameObject> allTargets = new List<GameObject>();
        foreach (GameObject target in targetObjects)
        {
            if (target == null) continue;
            allTargets.Add(target);

            if (includeChildren)
            {
                Transform[] children = target.GetComponentsInChildren<Transform>(true);
                foreach (Transform child in children)
                {
                    if (child.gameObject != target && !allTargets.Contains(child.gameObject))
                    {
                        allTargets.Add(child.gameObject);
                    }
                }
            }
        }

        Undo.SetCurrentGroupName("Prefab Component Copier - Apply");
        int undoGroup = Undo.GetCurrentGroup();

        foreach (GameObject target in allTargets)
        {
            if (target == null) continue;

            Undo.RegisterCompleteObjectUndo(target, "Component Copy");

            if (copyTag)
            {
                target.tag = sourceObject.tag;
            }

            if (copyLayer)
            {
                target.layer = sourceObject.layer;
            }

            for (int i = 0; i < sourceComponents.Count; i++)
            {
                if (!componentToggles[i]) continue; 
                if (sourceComponents[i] == null) continue;

                System.Type compType = sourceComponents[i].GetType();

                Component existingComp = target.GetComponent(compType);

                if (existingComp != null)
                {
                    ComponentUtility.CopyComponent(sourceComponents[i]);
                    ComponentUtility.PasteComponentValues(existingComp);
                }
                else
                {
                    ComponentUtility.CopyComponent(sourceComponents[i]);
                    ComponentUtility.PasteComponentAsNew(target);
                }

                componentsCopied++;
            }

            totalProcessed++;
        }

        Undo.CollapseUndoOperations(undoGroup);
    }

    private void DrawSeparator()
    {
        GUILayout.Space(2);
        Rect rect = EditorGUILayout.GetControlRect(false, 1);
        rect.height = 1;
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 1));
        GUILayout.Space(2);
    }
}
