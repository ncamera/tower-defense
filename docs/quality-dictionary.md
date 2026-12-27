# Quality dictionary for The Last Linocut

Use this index to choose an experiment for the elevated, ink-on-paper battlefield.
It contains 345 entries across 17 areas. Cloud Shadows appears under both
Shadows & Occlusion and Atmosphere & Sky. Named renderer features and vendor products
are references. Check engine support, hardware requirements and licensing
before proposing an integration.

Start with **World Building**, **Game Feel** and **Audio**. A player should
spot an approaching heavy, land the Seal and know whether it connected, even
with particles and shake disabled. Compare the same crowded night at gameplay
zoom. Check the [player experience](player-experience.md) in both languages
and keep essential cues legible without color or sound alone.

**Test** means a good question for the current game. **Conditional** means
wait for a specific readability or art problem. **Defer** means the technique
would need a new scene, hardware target or strong measured benefit. Each
priority applies to the question at hand.

| Area | Entries | Suggested experiment |
| --- | ---: | --- |
| [Lighting](#lighting) | 42 | **Test** · Can a rim pick out a heavy in a crowd without bleaching the paper? |
| [Shadows & Occlusion](#shadows--occlusion) | 23 | **Test** · Do enemies look grounded even when the cheapest preset disables cast shadows? |
| [Reflections](#reflections) | 13 | **Conditional** · Can one clean glint separate wax from ink without resembling an interaction cue? |
| [Ray Tracing & Path Tracing](#ray-tracing--path-tracing) | 15 | **Defer** · Would an offline lighting reference answer the art question before runtime work begins? |
| [Materials & Surfaces](#materials--surfaces) | 44 | **Test** · Can the player tell dry paper, wet ink and hot wax apart at gameplay scale? |
| [Geometry & Detail](#geometry--detail) | 27 | **Test** · Which contours remain recognizable when several dozen imps overlap? |
| [Atmosphere & Sky](#atmosphere--sky) | 20 | **Conditional** · Can a shift of shadow announce dusk without reducing road contrast? |
| [Water](#water) | 12 | **Defer** · Which small-scale surface techniques could transfer to a spreading ink pool? |
| [Foliage & Nature](#foliage--nature) | 16 | **Defer** · Would motion outside the road attract attention away from a threat? |
| [Post-Processing & Camera](#post-processing--camera) | 27 | **Test** · Does the brightest stamp leave the road, cursor and prices readable? |
| [Anti-Aliasing & Upscaling](#anti-aliasing--upscaling) | 13 | **Test** · Which mode keeps one-pixel ink strokes stable while the rider moves? |
| [Animation & Characters](#animation--characters) | 24 | **Test** · Can the player read a windup, impact and recovery in silhouette? |
| [VFX & Physics](#vfx--physics) | 15 | **Test** · Can each weapon leave a distinct mark when cosmetic particle counts reach zero? |
| [Game Feel](#game-feel) | 14 | **Test** · With shake and sound disabled, can players still tell a heavy hit from a miss? |
| [Audio](#audio) | 12 | **Test** · Can a gate warning cut through rapid Type shots at a comfortable volume? |
| [World Building](#world-building) | 17 | **Test** · Where does a new player look first on the page and what do they try to click? |
| [Performance](#performance) | 11 | **Test** · Which measured bottleneck changes when a single option is switched? |

For a performance experiment, isolate one variable, match the workload and
record hardware, build, resolution, sample window, frame and tick percentiles,
CPU and GPU timings and peak memory. Compare against the
[siege measurements](siege-metrics.md). A preset changes several variables
together, so its results cannot identify the cost of one effect.

## Lighting

| Keyword | Meaning or use |
| --- | --- |
| Global Illumination (GI) | Model light bouncing between surfaces. |
| Real-time GI | Update indirect light as objects or lights change. |
| Baked GI | Precompute indirect light for a largely fixed set. |
| Lightmaps | Store precomputed illumination in textures mapped to scenery. |
| Light Probes | Sample illumination at points to light moving objects. |
| Irradiance Volumes | Interpolate diffuse lighting across a 3D region. |
| DDGI (Dynamic Diffuse Global Illumination) | Refresh a grid of probes with traced lighting and visibility. |
| Radiance Cache | Reuse previously estimated light at nearby positions or directions. |
| Surfel GI | Represent surfaces as small oriented patches that exchange light. |
| Voxel GI (VXGI) | Approximate bounce light using a volume of occupied cells and radiance. |
| Screen-Space GI (SSGI) | Estimate indirect light from visible pixels. Watch for edge loss. |
| Lumen-style Hybrid GI | Combine screen traces with scene tracing to find offscreen light. |
| Multi-Bounce Indirect Light | Follow reflected light through several surface interactions. |
| Color Bleeding | Let light reflected by red wax tint nearby paper. |
| Sky Light | Provide ambient light from the surrounding sky. |
| Skylight Occlusion | Darken areas where geometry hides the sky. |
| Bent Normals | Store a representative open direction for ambient lighting. |
| Spherical Harmonics (SH) Lighting | Encode broad directional lighting with a few coefficients. |
| Image-Based Lighting (IBL) | Light surfaces from an environment image. |
| HDRI Environment Lighting | Use a panorama that preserves bright light sources alongside dim surroundings. |
| Physical Sun & Sky | Link sunlight and sky color through an atmosphere model. |
| Directional Light | Cast parallel rays across the page for a consistent shadow direction. |
| Point / Spot / Rect / Area Lights | Choose an omnidirectional source, a cone or an emitting surface. |
| LTC Area Lights | Approximate reflections of polygonal lights with transformed cosine distributions. |
| IES Light Profiles | Reproduce a fixture's measured angular intensity pattern. |
| Light Functions / Gobos / Cookies | Project a pattern through a light, like a cut-paper stencil. |
| Emissive Lighting | Make a surface glow. Lighting its neighbors requires a separate transport method. |
| Practical Lights | Show the actual lamp or flame in the scene. |
| Motivated Lighting | Place extra lighting where a visible or implied source explains it. |
| Three-Point Lighting | Shape a subject with key, fill and back lights. |
| Rim Light | Outline a dark enemy with a thin stroke of light. |
| Bounce Card / Fill Light | Lift deep shadows with a reflector or secondary light. |
| Light Portals | Guide environment-light sampling toward openings. |
| Clustered Forward / Deferred Lighting | Group lights by view volume for shading geometry or stored surface data. |
| Tiled Lighting | Build local light lists for rectangular regions of the screen. |
| Many-Light Sampling | Estimate contributions from a subset of many light sources. |
| ReSTIR | Reuse weighted light samples across pixels and frames. |
| MegaLights-style Stochastic Lighting | Sample promising lights per pixel and reconstruct direct lighting from noisy estimates. |
| Light Leaking Prevention | Check for illumination crossing thin walls, especially around the Press. |
| Physically Based Light Units (Lux, Lumens, Candela) | Specify incident illuminance, emitted luminous flux and directional intensity respectively. |
| Kelvin Color Temperature | Choose a warmer or cooler illuminant along a temperature scale. |
| Time-of-Day Lighting | Shift light angle and tint between planning and combat. |

[Godot GI choices](https://docs.godotengine.org/en/stable/tutorials/3d/global_illumination/introduction_to_global_illumination.html) · [DDGI](https://github.com/NVIDIAGameWorks/RTXGI-DDGI) · [LTC](https://eheitzresearch.wordpress.com/415-2/) · [ReSTIR](https://research.nvidia.com/labs/rtr/publication/bitterli2020spatiotemporal/) · [Lumen](https://dev.epicgames.com/documentation/en-us/unreal-engine/lumen-global-illumination-and-reflections-in-unreal-engine) · [MegaLights](https://dev.epicgames.com/documentation/en-us/unreal-engine/megalights-in-unreal-engine)

## Shadows & Occlusion

| Keyword | Meaning or use |
| --- | --- |
| Shadow Maps | Compare surface depth against a depth image seen from a light. |
| Cascaded Shadow Maps (CSM) | Split the camera range across several directional shadow maps. |
| Cascade Blending | Fade between adjacent shadow ranges to hide seams. |
| Virtual Shadow Maps | Allocate fine shadow texture pages where visible surfaces need them. |
| PCF Soft Shadows | Average nearby depth comparisons to soften a shadow edge. |
| PCSS (Percentage-Closer Soft Shadows) | Estimate blocker distance to vary the width of a shadow's penumbra. |
| Contact Shadows | Add short shadows where boots or machinery meet the page. |
| Screen-Space Shadows | Trace along visible depth toward a light to detect blockers. |
| Distance Field Shadows | Use distance-to-surface estimates to trace potential occluders. |
| Capsule Shadows | Represent body parts with simple rounded shadow casters. |
| Ray-Traced Shadows | Trace visibility rays from surfaces toward lights. |
| Cloud Shadows | Modulate direct light with a moving cloud mask. |
| Shadow Bias / Slope Bias | Tune depth offsets to balance self-shadow artifacts against detached shadows. |
| Ambient Occlusion (AO) | Estimate how much of the surrounding hemisphere is blocked. |
| SSAO | Approximate local occlusion with neighboring depth samples. |
| HBAO+ | Estimate ambient shadowing with NVIDIA's screen-space occlusion technique. |
| GTAO | Estimate diffuse visibility by integrating horizons over screen-space slices. |
| Ray-Traced AO (RTAO) | Sample nearby obstacles with rays across a surface hemisphere. |
| Distance Field AO | Estimate ambient visibility from scene distance fields. |
| Baked AO | Store static crevice darkening in textures or vertex data. |
| Specular Occlusion | Attenuate reflections hidden by surrounding geometry. |
| Micro-Shadowing | Approximate how tiny surface features block direct light. |
| Horizon-Based Occlusion | Find blocking angles around a point to estimate its exposure. |

[NVIDIA HBAO+](https://developer.nvidia.com/rendering-technologies/horizon-based-ambient-occlusion-plus) · [Intel XeGTAO](https://github.com/GameTechDev/XeGTAO)

## Reflections

| Keyword | Meaning or use |
| --- | --- |
| Screen-Space Reflections (SSR) | Trace reflected directions through the current view's depth. |
| Hi-Z SSR | Traverse a depth pyramid to skip empty intervals in screen traces. |
| Reflection Probes | Supply nearby objects with a local reflected environment. |
| Reflection Captures | Record the surroundings for reuse in reflective shading. |
| Box-Projected / Parallax-Corrected Cubemaps | Adjust a reflection lookup using the estimated boundaries of a room. |
| Planar Reflections | Render a mirrored camera view for a flat reflective surface. |
| Ray-Traced Reflections | Follow reflected rays into scene geometry beyond the camera view. |
| Hybrid Reflections (SSR + RT Fallback) | Trace the scene when screen-space information runs out. |
| Stochastic SSR | Vary reflected sample directions to estimate rough reflections. |
| Glossy Reflections | Blur reflected detail according to surface roughness. |
| Fresnel | Vary reflected energy with the viewing angle. |
| Specular Highlights | Show bright light reflections on metal type and wax ridges. |
| Specular Anti-Aliasing | Filter tiny highlights to reduce sparkle in motion. |

## Ray Tracing & Path Tracing

| Keyword | Meaning or use |
| --- | --- |
| Hardware Ray Tracing | Use dedicated GPU support for ray traversal and intersections. |
| Ray Queries / Inline Ray Tracing | Request intersections from within a shader. |
| BVH (Bounding Volume Hierarchy) | Skip groups of primitives by testing nested bounds. |
| TLAS / BLAS | Organize instances at the top level and local geometry below. |
| RT Global Illumination (RTGI) | Trace rays to estimate indirect lighting. |
| RT Reflections | Trace reflected views of nearby and offscreen objects. |
| RT Shadows | Test which parts of an emitter a surface can see. |
| RT Translucency | Trace light through partially transparent materials. |
| RT Caustics | Model light concentrated by reflection or refraction. |
| Path Tracing | Average sampled paths of light through successive interactions. |
| Denoising | Reconstruct a stable image from noisy samples. |
| SVGF / Temporal Denoiser | Accumulate history and use variance estimates to guide spatial filtering. |
| NRD-style Denoising | Reconstruct noisy lighting signals with specialized spatial and temporal filters. |
| Importance Sampling | Favor paths likely to contribute more light and compensate for sampling probability. |
| Blue Noise Sampling | Distribute sampling error toward fine spatial frequencies. |

[Direct3D ray tracing](https://learn.microsoft.com/en-us/windows/win32/direct3d12/direct3d-12-raytracing) · [SVGF paper](https://research.nvidia.com/labs/rtr/publication/schied2017spatiotemporal/) · [NRD library](https://github.com/NVIDIA-RTX/NRD)

## Materials & Surfaces

| Keyword | Meaning or use |
| --- | --- |
| PBR (Physically Based Rendering) | Use consistent rules for how materials reflect and transmit light. |
| Metallic / Roughness Workflow | Describe metallic character separately from the spread of reflections. |
| Albedo / Base Color | Set intrinsic surface color before lighting. |
| Normal Maps | Perturb shading normals to suggest carved grooves. |
| Detail Normal Maps | Overlay smaller bumps, such as paper fibers. |
| Roughness Maps | Vary the sharpness of reflections across a surface. |
| Height Maps | Store relief as scalar heights. |
| Parallax Occlusion Mapping (POM) | Trace a height field to offset texture lookups and simulate recesses. |
| Displacement | Move surface points to create actual relief. |
| Tessellation | Subdivide patches into finer triangles. |
| Micro-Displacement | Displace densely subdivided geometry for very fine relief. |
| Triplanar Mapping | Blend texture projections from three axes on irregular props. |
| Layered Materials | Stack surface properties like varnish over wood. |
| Material Blending | Mix material properties with a mask or procedural rule. |
| Vertex Color Blending | Paint blend weights directly onto mesh vertices. |
| Height-Based Blending | Use relief to let ink settle into low grooves first. |
| Clear Coat | Add a separate reflective finish over a base material. |
| Anisotropy | Stretch highlights along a preferred direction, such as brushed brass. |
| Sheen | Add a soft grazing highlight for fibers or cloth. |
| Thin-Film Iridescence | Shift reflected color with angle and film thickness. |
| Subsurface Scattering (SSS) | Model light traveling within wax before exiting nearby. |
| Screen-Space Subsurface Scattering | Approximate light diffusion by filtering visible surface shading. |
| Translucency | Allow light through a surface with partial scattering. |
| Two-Sided Foliage Shading | Shade both faces of thin leaves, including backlighting. |
| Transmission | Control the share of light passing through a material. |
| Multi-Scatter Energy Compensation | Restore energy lost when a model omits repeated microfacet reflections. |
| GGX / Microfacet BRDF | Use a statistical distribution of tiny facet orientations to shape reflections. |
| Detail Textures | Add a second scale of surface variation. |
| Texture Atlases | Pack many small images into a shared texture. |
| Trim Sheets | Reuse strips of ornament along borders and prop edges. |
| Tileable Textures | Repeat seamless patterns over large surfaces. |
| Texture Bombing / Anti-Tiling | Scatter transformed stamps to break visible repetition. |
| Stochastic Texturing | Blend randomized samples to hide tile boundaries. |
| Decals | Project temporary ink stains or persistent maker's marks. |
| Deferred Decals | Modify stored surface attributes before deferred lighting. |
| Mesh Decals | Place fitted geometry carrying a local surface treatment. |
| Wear & Tear / Edge Wear | Expose lighter material along repeatedly struck corners. |
| Weathering | Show long-term changes such as fading or oxidation. |
| Grime / Dirt Masks | Limit dirt to chosen regions with a texture or rule. |
| Curvature Maps | Locate ridges and cavities for selective wear. |
| Wetness / Rain Puddles | Change color and roughness where liquid accumulates. |
| Snow Accumulation | Build coverage by slope, exposure and shelter. |
| Moss / Age Layers | Add growth or patina where the setting supports it. |
| Procedural Materials | Generate patterns from coordinates, noise and adjustable rules. |

[Godot materials](https://docs.godotengine.org/en/stable/tutorials/3d/standard_material_3d.html) · [Filament shading models](https://google.github.io/filament/main/filament.html)

## Geometry & Detail

| Keyword | Meaning or use |
| --- | --- |
| Level of Detail (LOD) | Reduce mesh complexity as projected size shrinks. |
| HLOD (Hierarchical LOD) | Replace distant groups with simpler aggregate representations. |
| Virtual Geometry (Nanite-style) | Stream and select fine geometry clusters according to visible detail. |
| Meshlets / Cluster Culling | Reject small triangle groups before drawing them. |
| GPU-Driven Rendering | Move visibility decisions and draw preparation onto the GPU. |
| Indirect Draw | Read draw parameters from a buffer, potentially prepared by the GPU. |
| Instancing | Repeat a mesh with per-copy transforms and variation. |
| Hierarchical Instanced Meshes | Group repeated meshes spatially for visibility and detail selection. |
| Impostors | Represent a complex object with a rendered image. |
| Octahedral Impostors | Select pre-rendered views using an octahedral direction map. |
| Billboards | Face a flat sprite toward the camera. |
| Mesh Simplification | Remove triangles while preserving important features. |
| Bevel / Chamfer Edges | Cut sharp corners to catch narrow strokes of light. |
| Weighted Normals | Favor larger or more significant faces when smoothing shading. |
| Smoothing Groups | Specify which neighboring faces share smooth shading. |
| Silhouette Detail | Spend geometry on the heavy's shoulders before hidden engraving. |
| Kitbashing | Assemble new props from existing parts. |
| Modular Assets | Build reusable pieces with matching scale and attachment points. |
| Frustum Culling | Skip objects outside the camera volume. |
| Occlusion Culling | Skip objects hidden behind other geometry. |
| Hi-Z Occlusion | Test projected bounds against hierarchical depth. |
| Distance Culling | Stop drawing objects beyond a chosen range. |
| Streaming | Load or release asset data as demand changes. |
| Virtual Texturing | Keep selected pages of a large texture resident. |
| Runtime Virtual Texturing | Generate and cache texture pages during play. |
| Mipmapping | Use prefiltered, progressively smaller texture levels to limit shimmer. |
| Texture Streaming | Load texture detail according to visible size and memory budget. |

[Godot 3D optimization](https://docs.godotengine.org/en/stable/tutorials/performance/optimizing_3d_performance.html) · [Nanite](https://dev.epicgames.com/documentation/en-us/unreal-engine/nanite-virtualized-geometry-in-unreal-engine)

## Atmosphere & Sky

| Keyword | Meaning or use |
| --- | --- |
| Physical Sky Atmosphere | Model how light travels through air. |
| Rayleigh Scattering | Model wavelength-dependent scattering by very small particles. |
| Mie Scattering | Model scattering by larger particles such as haze droplets. |
| Aerial Perspective | Fade distant colors toward atmospheric light. |
| Height Fog | Vary fog density with altitude. |
| Exponential Height Fog | Reduce density exponentially as altitude rises. |
| Volumetric Fog | Accumulate light and extinction through a 3D medium. |
| Froxel Fog | Evaluate fog in cells aligned with the camera frustum. |
| God Rays / Light Shafts | Reveal beams around intervening shapes through scattering or filtering. |
| Crepuscular Rays | Show alternating sunlit and shaded bands through atmospheric haze. |
| Volumetric Clouds | Render clouds as illuminated volumes with internal density. |
| Cloud Shadows | Connect cloud motion overhead to shade crossing the ground. |
| Sky Dome | Wrap a sky image around the scene. |
| Star Field / Night Sky | Establish night with distant points of light and a dark sky. |
| Moonlight | Give night a distinct directional key. |
| Weather System | Coordinate lighting, particles, sound and surface changes over time. |
| Rain / Snow Particles | Represent precipitation with small moving sprites or meshes. |
| Wind System | Share direction and gust timing across affected objects. |
| Dust / Haze | Suggest airborne paper dust in lit regions. |
| Heat Shimmer | Distort background detail around a heat source. |

## Water

| Keyword | Meaning or use |
| --- | --- |
| FFT Ocean | Synthesize waves from a frequency spectrum using a fast Fourier transform. |
| Gerstner Waves | Move surface points on looping paths to form peaked waves. |
| Water Caustics | Project concentrated patterns of light beneath moving water. |
| Underwater Fog | Attenuate visibility with distance traveled underwater. |
| Refraction | Bend light as it crosses a material boundary. |
| Foam | Mark breaking crests or disturbed edges with bubbles. |
| Shoreline Waves | Animate repeated advances and retreats at the waterline. |
| Flow Maps | Store local directions for moving surface textures. |
| Depth-Based Water Color | Tint water according to the thickness of liquid in view. |
| Water Reflections | Distort reflected surroundings with changing wave normals. |
| Wet Surfaces | Alter highlights and diffuse color where liquid coats a solid. |
| Ripples | Expand small waves outward from a point of contact. |

[GPU Gems on water simulation](https://developer.nvidia.com/gpugems/gpugems/part-i-natural-effects/chapter-1-effective-water-simulation-physical-models)

## Foliage & Nature

| Keyword | Meaning or use |
| --- | --- |
| Foliage Wind Animation | Sway plants with coordinated gusts and individual variation. |
| Vertex Wind | Offset mesh vertices according to wind and local stiffness. |
| Pivot Painter | Encode pivots and hierarchy data in textures for shader animation. |
| Grass Instancing | Repeat small blade clusters economically across terrain. |
| Grass Interaction | Bend blades near moving units or impacts. |
| Tree Impostors | Replace distant trees with pre-rendered views. |
| Foliage Translucency | Let thin plant surfaces transmit diffuse light. |
| Leaf Backlighting | Brighten foliage when a light shines through it toward the camera. |
| Alpha-to-Coverage | Convert opacity into a multisample coverage mask for cutout edges. |
| Dithered LOD Transition | Use complementary pixel patterns to exchange detail levels gradually. |
| Procedural Scattering | Place many objects with controlled randomness. |
| Biome Rules | Select vegetation according to local environmental conditions. |
| Ground Cover | Fill sparse terrain with low vegetation. |
| Rocks & Debris Scattering | Cluster small props away from build sites and routes. |
| Terrain Blending | Ease the visible seam where props meet the ground. |
| Landscape Layers | Mix terrain surfaces using masks or painted weights. |

[Pivot Painter](https://dev.epicgames.com/documentation/en-us/unreal-engine/pivot-painter-tool-2.0-in-unreal-engine)

## Post-Processing & Camera

| Keyword | Meaning or use |
| --- | --- |
| HDR Rendering | Preserve values brighter than display white for subsequent processing. |
| Tone Mapping | Compress scene luminance into the range a display can show. |
| ACES | A color management system with scene encodings and output transforms. Some engines offer a fitted curve only. |
| Filmic Tone Curve | Shape shadows, midtones and highlight roll-off for a film-like response. |
| AgX | A display transform that softens highlights and desaturates intense colors. |
| Color Grading | Adjust tonal balance and palette across the scene. |
| LUTs | Apply a stored color transformation through lookup tables. |
| Auto-Exposure / Eye Adaptation | Adjust exposure over time as brightness changes. Check for pumping after hits. |
| EV100 Exposure | Express exposure value relative to ISO 100. |
| Local Exposure | Adjust the brightness of different image regions independently. |
| Bloom | Spread bright energy into nearby pixels. Keep it off small text. |
| Lens Flare | Simulate stray light inside a camera lens. |
| Anamorphic Flare | Stretch bright sources into directional streaks. |
| Depth of Field (DoF) | Blur regions outside the focus range. |
| Bokeh | Control the shape and character of out-of-focus highlights. |
| Motion Blur | Smear movement across a simulated exposure interval. |
| Per-Object Motion Blur | Use each object's movement to blur it independently of camera motion. |
| Chromatic Aberration | Separate color channels slightly to imitate lens dispersion. |
| Vignette | Darken the perimeter to guide the eye inward. |
| Film Grain | Introduce fine luminance or color noise. |
| Lens Distortion | Warp straight lines to mimic optical curvature. |
| Sharpening | Increase local contrast around edges. Inspect ink outlines for halos. |
| Physical Camera (Aperture, Shutter, ISO) | Model how lens opening, exposure duration and sensitivity affect the image. |
| Cine Camera | Group lens, focus and framing controls for authored shots. |
| Focal Length / Sensor Size | Set perspective field of view through their ratio. |
| Camera Shake | Displace or rotate the view briefly. Preserve aim and offer a zero setting. |
| White Balance | Compensate for illumination color to keep neutral paper consistent. |

[Godot environment and post-processing](https://docs.godotengine.org/en/stable/tutorials/3d/environment_and_post_processing.html)

## Anti-Aliasing & Upscaling

| Keyword | Meaning or use |
| --- | --- |
| TAA (Temporal Anti-Aliasing) | Combine samples across frames to smooth edges. Check moving targets for trails. |
| TSR (Temporal Super Resolution) | Reconstruct a higher-resolution image over time with Epic's temporal upscaler. |
| DLSS | NVIDIA's neural rendering suite, including Super Resolution. |
| FSR | AMD's FidelityFX Super Resolution family of image reconstruction methods. |
| XeSS | Intel's rendering suite, including AI-assisted super resolution. |
| MSAA | Sample geometry coverage multiple times per pixel to smooth polygon edges. |
| FXAA | Detect and smooth high-contrast edges in the finished image. |
| SMAA | Recognize edge patterns and blend neighboring samples accordingly. |
| Temporal Reprojection | Map current surfaces to their previous frame positions to reuse history. |
| Jitter | Offset the projection slightly between frames to gather subpixel samples. |
| Motion Vectors | Describe projected movement between frames for individual surfaces. |
| Dynamic Resolution | Vary 3D render size with load while preserving native UI detail. |
| Frame Generation | Synthesize intermediate displayed frames. Measure input latency separately. |

[Godot antialiasing](https://docs.godotengine.org/en/stable/tutorials/3d/3d_antialiasing.html) · [TSR](https://dev.epicgames.com/documentation/en-us/unreal-engine/temporal-super-resolution-in-unreal-engine) · [DLSS](https://github.com/NVIDIA/DLSS) · [FidelityFX](https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK) · [XeSS](https://github.com/intel/xess)

## Animation & Characters

| Keyword | Meaning or use |
| --- | --- |
| Skeletal Animation | Pose a mesh through a hierarchy of bones. |
| Control Rig | Provide an animator-facing system of controls and constraints for posing bones. |
| IK (Inverse Kinematics) | Solve joint rotations to place a hand or foot at a target. |
| Full-Body IK | Distribute corrections through the whole pose to reach several goals. |
| Foot IK / Foot Placement | Align feet to ground height and slope. |
| Motion Matching | Search a motion library for a pose and trajectory that fit current movement. |
| Animation Blending | Mix multiple poses for a smooth transition. |
| Blend Spaces | Choose and combine motions by parameters such as direction and speed. |
| State Machines | Define permitted transitions between actions such as aiming and firing. |
| Root Motion | Drive movement from the displacement authored in a clip. |
| Motion Warping | Adjust an animation's trajectory to reach a particular target. |
| Procedural Animation | Drive a springy Press lever or an imp's stride with runtime rules. |
| Additive Animation | Layer a recoil offset over the current pose. |
| Ragdoll | Let connected physical bodies drive a skeleton. |
| Physical Animation | Use forces to follow a desired pose while reacting to contact. |
| Cloth Simulation | Model fabric bending, stretching and colliding. |
| Hair / Groom | Author the shape and flow of hair or fur. |
| Strand Hair | Represent hair with individual or grouped curves. |
| Facial Animation | Pose features to convey expression or speech. |
| Blend Shapes / Morph Targets | Interpolate between authored vertex positions. |
| Eye Shading | Separate iris detail from bright surface reflections. |
| Skin Shading | Model skin's reflective layer and diffuse light transport. |
| Secondary Motion | Let a quill tip lag behind its shaft and settle. |
| Retargeting | Adapt a motion clip to another skeleton. |

## VFX & Physics

| Keyword | Meaning or use |
| --- | --- |
| Particle Systems | Emit and update many small visual elements with bounded lifetimes. |
| GPU Particles | Run particle updates in parallel on the graphics processor. |
| Niagara-style VFX | Compose effects from reusable emitters, modules and shared parameters. |
| Flipbook Textures | Animate a sprite by stepping through frames on a texture sheet. |
| Soft Particles | Fade transparent sprites where they intersect opaque geometry. |
| Fluid Simulation | Evolve flow fields to move ink or mist. |
| Smoke / Fire Simulation | Model rising hot gases, density and cooling. |
| Destruction | Swap or deform intact structures to show damage. |
| Fracture | Split geometry into fragments along chosen or generated boundaries. |
| Rigid Body Physics | Simulate motion and collisions of non-deforming solids. |
| Vehicle Physics | Model suspension, propulsion and wheel contact. |
| Soft Body | Simulate deformable objects that respond to forces. |
| Debris | Throw short-lived chips or type fragments away from an impact. |
| Impact Effects | Align a cut, splat or compressed wax ring to the hit position. |
| Screen-Space Effects | Apply visual feedback in image coordinates. Protect menu and HUD layers. |

## Game Feel

| Keyword | Meaning or use |
| --- | --- |
| Hit Stop | Hold an impact pose briefly. Keep authoritative ticks and input predictable. |
| Screen Shake | Apply a brief frame offset with adjustable strength and a stable HUD. |
| Camera Lag / Smoothing | Dampen abrupt tracking motion without making aiming drift. |
| Camera Look-Ahead | Bias framing toward movement or an approaching threat. |
| Coyote Time | Allow a jump briefly after leaving a ledge. Relevant only to traversal mechanics. |
| Input Buffering | Remember a valid early command for a short window before an action is ready. |
| Animation Canceling | Define when another command may interrupt recovery. |
| Juice | Coordinate sound, motion and visual response around one meaningful action. |
| Haptics / Rumble | Use short, optional controller vibration to distinguish events. |
| Responsive Controls | Minimize delay from a command to visible acknowledgement. |
| Easing Curves | Shape acceleration and settling, such as a fast punch and slow release. |
| Squash & Stretch | Compress an imp on contact and extend it on rebound. |
| Anticipation | Pull the stamp upward just before it strikes. |
| Follow-Through | Let the stamp handle oscillate after the head lands. |

## Audio

| Keyword | Meaning or use |
| --- | --- |
| Spatial Audio | Place sounds relative to the listener so threats have a direction. |
| HRTF | Filter sound for each ear to suggest direction over headphones. |
| Occlusion / Obstruction | Attenuate or filter sound when an obstacle blocks its path. |
| Reverb Zones | Change the apparent room response by listener or source region. |
| Convolution Reverb | Apply a recorded or synthesized impulse response to a sound. |
| Ambisonics | Represent a directional sound field that can rotate with the listener. |
| Procedural Audio | Generate small variations in clicks, cuts and stamp thuds from parameters. |
| Adaptive Music | Change musical layers or transitions with the game state. |
| Dynamic Mixing | Lower repeated impacts temporarily to leave space for a warning. |
| Footstep Surface Detection | Select contact sounds from the material underfoot. |
| Doppler Effect | Shift perceived frequency with relative radial motion. |
| Ambient Soundscapes | Layer quiet workshop sounds around deliberate gaps in combat. |

## World Building

| Keyword | Meaning or use |
| --- | --- |
| World Partition / Streaming | Divide a large environment into cells that can load independently. |
| Open World Streaming | Keep nearby content available as the player travels continuously. |
| Procedural Content Generation (PCG) | Generate layouts or details from authored rules and seeds. |
| Data Layers | Group objects by state, such as a workshop before and after a siege. |
| Level Instances | Reuse a composed group of scenery as a unit. |
| Landscape Sculpting | Shape terrain elevation and contours. |
| Spline Tools | Edit curves that guide routes, borders or object placement. |
| Road Generation | Build a consistent road surface from the simulation path. |
| Set Dressing | Arrange tools, offcuts and stains to give the workshop a history. |
| Environmental Storytelling | Show how the siege unfolded through physical clues on the page. |
| Composition | Balance the road, gate and empty space around the main action. |
| Leading Lines | Guide the eye toward the gate with converging carved marks. |
| Value Hierarchy | Reserve strong light-dark separation for threats and primary actions. |
| Color Scripting | Plan palette changes across day, night and the final warning. |
| Silhouette Readability | Distinguish imps, heavies and the rider by outline alone. |
| Scale Reference | Use a familiar piece of type to anchor the size of the scene. |
| Clutter / Props | Keep decorative tools quieter than usable build sites. |

## Performance

| Keyword | Meaning or use |
| --- | --- |
| Frame Budget | Allocate time per displayed frame. At 60 fps the interval is about 16.67 ms. |
| GPU Profiling | Time individual rendering passes to identify expensive GPU work. |
| Draw Call Batching | Group compatible draws to reduce submission overhead. |
| Async Compute | Overlap independent compute and graphics work when resources allow. |
| Shader Caching | Reuse compiled shader variants to reduce repeated compilation. |
| PSO Precaching | Prepare pipeline state objects before first use to reduce gameplay hitches. |
| Variable Rate Shading | Vary how many pixels share a shading evaluation. |
| Overdraw Reduction | Avoid repeatedly shading the same pixels, especially beneath stacked effects. |
| Memory Streaming | Load and release data progressively within a residency budget. |
| Bindless Rendering | Index a pool of shader resources without rebinding each object separately. |
| Render Graph | Declare passes and resource dependencies to organize scheduling and transient memory. |

[PSO precaching](https://dev.epicgames.com/documentation/en-us/unreal-engine/pso-precaching-for-unreal-engine) · [Local benchmark protocol](siege-metrics.md)
