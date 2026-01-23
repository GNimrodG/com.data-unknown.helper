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

### Blendshape Animation Creator

A tool for creating animations with blendshapes across multiple objects. Perfect for batch-creating blendshape animations on multiple SkinnedMeshRenderers.

#### Usage

1. Open the tool from **Tools > data_unknown > Blendshape Animation Creator**
2. Select or create an animation clip
3. Add target objects (SkinnedMeshRenderer)
4. Click "Refresh Blendshapes" to scan all objects
5. Use the search bar to filter blendshapes (optional)
6. Select which blendshapes you want to animate
7. Configure animation settings:
   - **Single Keyframe**: Creates a single keyframe at a specific time with a fixed value
   - **Normal Mode**: Creates keyframes from start to end time with configurable values
   - **In/Out Animation**: Creates animation that goes from start → end → start
8. Click "Create Animation"

#### Features

- **Multiple Objects**: Add multiple SkinnedMeshRenderer objects to animate
- **Blendshape Selection**: Automatically detects all unique blendshapes across selected objects
- **Search Filter**: Quickly find specific blendshapes by name
- **Original Order**: Blendshapes appear in their original mesh order
- **Flexible Animation Modes**:
  - Single keyframe for static values
  - Start/End keyframes for transitions
  - In/Out animation for toggles
- **Batch Creation**: Creates animation curves for every selected blendshape on every object that has it

#### Example Use Case

If you have multiple body parts with the same blendshapes (e.g., "smile", "blink", "jaw_open") and want to create an animation that animates all of them together, this tool lets you select all the objects and blendshapes at once, saving significant time over manually creating curves for each object.

## Installation

Clone this repository into your Unity project's `Packages` folder:

```bash
cd Packages
git clone https://github.com/GNimrodG/com.data-unknown.helper.git
```

Unity will automatically detect and import the package.
