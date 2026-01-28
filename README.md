# data_unknown Helper Package

A collection of utility tools for Unity animation and scene management.

## Features

### Animation Key Duplicator

A powerful editor tool that allows you to duplicate animation keys from one object to another within the same animation clip.

#### Usage

1. Open the tool from **Tools > data_unknown > Animation Key Duplicator**
2. Select your animation clip
3. Enter the source object path (e.g., "Body")
4. Click "Refresh" to load available properties
5. Select which properties you want to duplicate
6. Enter the target object path (e.g., "Effects/GlowSticks")
7. Click "Duplicate Selected Keys"

#### Example Use Case

If you have an animation that animates `material._EmissionStrength1` on a "Body" object and you want to apply the same animation to another object in your scene, this tool makes it easy to duplicate those keys without manually recreating the animation.

### Shader Animation Creator

A comprehensive tool for creating animations with shader properties and blendshapes across multiple objects. Perfect for batch-creating animations on multiple Renderers or SkinnedMeshRenderers.

#### Usage

1. Open the tool from **Tools > data_unknown > Shader Animation Creator**
2. Select or create an animation clip
3. Choose your **Animation Mode**:
   - **Shader Properties**: Animate material shader properties
   - **Blendshapes**: Animate blendshapes on SkinnedMeshRenderers
4. Add target objects (Renderer for shader properties, SkinnedMeshRenderer for blendshapes)
5. For Shader Properties mode: Set the Material Index (default 0)
6. The tool automatically detects available properties/blendshapes
7. Use the search bar to filter items (optional)
8. Select which items you want to animate
9. Configure values for each selected item
10. Configure animation timing:
    - **Use Frames**: Toggle between frame-based or second-based timing
    - **Frame Rate**: Set the frame rate for conversion (default: 60)
    - **Single Keyframe**: Creates a single keyframe at a specific time/frame
    - **Normal Mode**: Creates keyframes from start to end time/frame
    - **In/Out Animation**: Creates animation that goes from start → end → start
11. Click "Create Animation"

#### Features

- **Dual Mode Support**: Switch between shader properties and blendshapes
- **Multiple Objects**: Add multiple Renderer or SkinnedMeshRenderer objects to animate
- **Auto-Detection**: Automatically detects all unique properties/blendshapes across selected objects
- **Search Filter**: Quickly find specific items by name
- **Reorderable List**: VRCFury-style object list with drag-to-reorder support
- **Frame/Second Toggle**: Work in frames (easier for animation) or seconds
- **Material Index Control**: Specify which material slot to animate
- **Flexible Animation Modes**:
  - Single keyframe for static values
  - Start/End keyframes for transitions
  - In/Out animation for toggles
- **Batch Creation**: Creates animation curves for every selected item on every object that has it
- **Smart Value Controls**:
  - Sliders (0-100) for blendshapes
  - Appropriate controls for float/color/vector shader properties
- **Auto-Refresh**: Automatically refreshes available items when objects change

#### Example Use Cases

**Shader Properties:**
If you want to animate `_EmissionStrength` on multiple objects simultaneously, add all the objects, select the property, set your start/end values, and create the animation in one click.

**Blendshapes:**
If you have multiple body parts with the same blendshapes (e.g., "smile", "blink", "jaw_open") and want to create an animation that animates all of them together, this tool lets you select all the objects and blendshapes at once, saving significant time over manually creating curves for each object.

## Installation

Clone this repository into your Unity project's `Packages` folder:

```bash
cd Packages
git clone https://github.com/GNimrodG/com.data-unknown.helper.git
```

Unity will automatically detect and import the package.
