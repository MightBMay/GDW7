using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lets you search for and select gameobjects in the hierarchy VIA components on them.
/// </summary>
public class ComponentFinder : EditorWindow {
    private Type _componentType;
    private GameObject _searchRoot;

    private readonly List<GameObject> _results = new();
    private int _currentIndex = -1;

    private ComponentTypeDropdown _componentDropdown;

    [MenuItem("Maytils/Component Finder")]
    public static void ShowWindow() {
        GetWindow<ComponentFinder>("Component Finder");
    }

    private void OnEnable() {
        // create dropdown here so we aren't doing it every OnGUI call
        // if something changes (component made/removed) it should update automatically, but worst case close and reopen the window lol.
        _componentDropdown = new ComponentTypeDropdown( 
            new AdvancedDropdownState(),
            OnComponentSelected
        );
    }

    private void OnGUI() {
        EditorGUILayout.LabelField(
            "Component Hierarchy Finder",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space();

        _searchRoot = (GameObject)EditorGUILayout.ObjectField(
            "Search Root",
            _searchRoot,
            typeof(GameObject),
            true
        );

        EditorGUILayout.Space();

        DrawComponentSelector();

        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(_componentType == null)) {
            if (GUILayout.Button("Search")) {
                Search();
            }
        }

        EditorGUILayout.Space();

        DrawResults();
    }

    private void DrawComponentSelector() {
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField(
            "Component Type",
            GUILayout.Width(EditorGUIUtility.labelWidth - 4)
        );

        string buttonText = _componentType != null
            ? _componentType.Name
            : "Select Component...";

        Rect buttonRect = EditorGUILayout.GetControlRect();

        if (EditorGUI.DropdownButton(
                buttonRect,
                new GUIContent(buttonText),
                FocusType.Keyboard)) {
            _componentDropdown.Show(buttonRect);
        }

        EditorGUILayout.EndHorizontal();
    }

    private void OnComponentSelected(Type type) {
        _componentType = type;

        _results.Clear();
        _currentIndex = -1;

        Repaint();
    }

    private void Search() {
        _results.Clear();
        _currentIndex = -1;

        if (_componentType == null)
            return;

        if (_searchRoot != null) {
            SearchHierarchy(_searchRoot.transform);
        } else {
            foreach (GameObject root in GetSceneRootObjects()) {
                SearchHierarchy(root.transform);
            }
        }

        if (_results.Count > 0) {
            _currentIndex = 0;
            SelectCurrent();
        }
    }

    private void SearchHierarchy(Transform current) {
        if (current.GetComponent(_componentType) != null) {
            _results.Add(current.gameObject);
        }

        for (int i = 0; i < current.childCount; i++) {
            SearchHierarchy(current.GetChild(i));
        }
    }

    private void DrawResults() {
        if (_results.Count == 0) {
            EditorGUILayout.HelpBox(
                "No search results.",
                MessageType.Info
            );

            return;
        }

        EditorGUILayout.LabelField(
            $"Found {_results.Count} object(s)",
            EditorStyles.boldLabel
        );

        EditorGUILayout.Space();

        EditorGUILayout.LabelField(
            $"Result {_currentIndex + 1} / {_results.Count}"
        );

        EditorGUILayout.BeginHorizontal();

        using (new EditorGUI.DisabledScope(_currentIndex <= 0)) {
            if (GUILayout.Button("Previous")) {
                _currentIndex--;
                SelectCurrent();
            }
        }

        using (new EditorGUI.DisabledScope(
                   _currentIndex >= _results.Count - 1)) {
            if (GUILayout.Button("Next")) {
                _currentIndex++;
                SelectCurrent();
            }
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        if (GUILayout.Button("Select All Results")) {
            Selection.objects = _results.ToArray();
        }

        EditorGUILayout.Space();

        EditorGUILayout.LabelField(
            "Current Object",
            EditorStyles.boldLabel
        );

        EditorGUI.BeginDisabledGroup(true);

        EditorGUILayout.ObjectField(
            _results[_currentIndex],
            typeof(GameObject),
            true
        );

        EditorGUI.EndDisabledGroup();
    }

    private void SelectCurrent() {
        if (_currentIndex < 0 || _currentIndex >= _results.Count)
            return;

        GameObject selected = _results[_currentIndex];

        Selection.activeGameObject = selected;
        EditorGUIUtility.PingObject(selected);
    }

    private static List<GameObject> GetSceneRootObjects() {
        List<GameObject> roots = new();

        for (int i = 0; i < SceneManager.sceneCount; i++) {
            Scene scene = SceneManager.GetSceneAt(i);

            if (!scene.isLoaded)
                continue;

            roots.AddRange(scene.GetRootGameObjects());
        }

        return roots;
    }
}


public class ComponentTypeDropdown : AdvancedDropdown {
    private readonly Action<Type> _onSelected;

    private readonly List<Type> _componentTypes;

    public ComponentTypeDropdown(
        AdvancedDropdownState state,
        Action<Type> onSelected)
        : base(state) {
        _onSelected = onSelected;

        minimumSize = new Vector2(300, 400);

        _componentTypes = GetAllComponentTypes();
    }

    protected override AdvancedDropdownItem BuildRoot() {
        AdvancedDropdownItem root =
            new AdvancedDropdownItem("Select Component");

        foreach (Type type in _componentTypes) {
            string namespaceName = string.IsNullOrEmpty(type.Namespace)
                ? "Global"
                : type.Namespace;

            AdvancedDropdownItem namespaceItem =
                FindOrCreateNamespace(root, namespaceName);

            namespaceItem.AddChild(
                new ComponentDropdownItem(
                    type.Name,
                    type
                )
            );
        }

        return root;
    }

    protected override void ItemSelected(
        AdvancedDropdownItem item) {
        if (item is ComponentDropdownItem componentItem) {
            _onSelected?.Invoke(componentItem.ComponentType);
        }
    }

    private static List<Type> GetAllComponentTypes() {
        List<Type> result = new();

        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies()) {
            Type[] types;

            try {
                types = assembly.GetTypes();
            } catch (ReflectionTypeLoadException e) {
                types = e.Types
                    .Where(type => type != null)
                    .ToArray();
            }

            foreach (Type type in types) {
                if (type == null)
                    continue;

                if (!typeof(Component).IsAssignableFrom(type))
                    continue;

                if (type.IsAbstract)
                    continue;

                if (type.IsGenericType)
                    continue;

                result.Add(type);
            }
        }

        return result
            .OrderBy(type => type.Namespace)
            .ThenBy(type => type.Name)
            .ToList();
    }

    private static AdvancedDropdownItem FindOrCreateNamespace(
        AdvancedDropdownItem root,
        string namespaceName) {
        AdvancedDropdownItem current = root;

        string[] parts = namespaceName.Split('.');

        foreach (string part in parts) {
            AdvancedDropdownItem next =
                current.childList?.FirstOrDefault(
                    child => child.name == part &&
                             !(child is ComponentDropdownItem)
                );

            if (next == null) {
                next = new AdvancedDropdownItem(part);
                current.AddChild(next);
            }

            current = next;
        }

        return current;
    }


    private class ComponentDropdownItem : AdvancedDropdownItem {
        public Type ComponentType { get; }

        public ComponentDropdownItem(
            string name,
            Type componentType)
            : base(name) {
            ComponentType = componentType;
        }
    }
}