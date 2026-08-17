# Prefab Component Copier

This Unity Editor tool copies selected components and their values from one GameObject to multiple target objects.

Use it when many objects need the same setup and you do not want to configure them one by one.

## Open

`Tools > Prefab Component Copier`

## How to Use

1. Configure one GameObject and assign it as the **Source**.
2. Select the components, Tag, and Layer you want to copy.
3. Add target objects from the Hierarchy, drag-and-drop area, or filters.
4. Enable **Apply to child objects as well** if needed.
5. Click **APPLY**.

Missing components are added automatically. Existing components receive the source values. `Transform` is not copied.

Use `Ctrl+Z` on Windows or `Cmd+Z` on macOS to undo the operation.

> Save your scene before large batch operations and check copied object references afterward.
