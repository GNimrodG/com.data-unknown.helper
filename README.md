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

## Installation

This package is already installed in your project's Packages folder.

## Version

1.0.0
