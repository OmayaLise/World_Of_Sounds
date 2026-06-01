# Procedural World Generation with Music
The goal of this project is to generate real-time audio and use it to procedurally create a terrain. The terrain is generated using the Marching Cubes algorithm.

![WorldGeneration Intergrat](./Screenshots/WorldGeneration3.png)

## Table of content
- [Feature](#feature)
    - [Audio Generation](#audio-generation)
    - [World Generation](#world-generation)
    - [Marching Cube](#marching-cube)
- [Improvement](#improvement)
- [Know bug](#known-bug)
- [Technology](#technology)
- [Credit](#credit)

## Feature
### Audio Generation
This part of the project is responsible for creating procedural audio in real time, which will later influence the [World Generation](#world-generation).<br>
Instead of playing pre-recorded sounds, the system generates multiple instruments and voices on the fly.
Each instrument can contain one or more voices, where each voice generates a waveform such as sine, triangle, square, or saw. Voices have adjustable parameters including amplitude, detune, and fade, allowing subtle variations in volume and pitch.
Instruments also include melody sets, which are sequences of musical notes that the voices play over time. <br>The system cycles through these melodies, smoothly transitioning between notes and melody sets according to tempo and random variations.
The generated audio is then sent to Unity’s audio system in real time, sample by sample, mixing all voices and instruments to produce the final sound output. The frequency spectrum of this audio can also be analyzed using FFT to extract amplitude values for low, mid, and high frequencies.

Sources: <br>
[Theory on sound waveforms](https://shahriyarshahrabi.medium.com/realtime-procedural-audio-and-synthesized-piano-in-unity-3d-a98496a6df5e)<br>
[Making procedural music in Unity](https://www.youtube.com/watch?v=FQnDgMuqqEw) (video)
### World Generation
The goal of this part is to **generates procedural terrains** based on **audio spectrum analysis**. <br>
1. The audio (from [audio generation](#audio-generation)) is sampled in real time and the frequency amplitudes are mapped to a heightmap using a spiral pattern
2. Post-processing steps such as normalization, Gaussian blur, and Diamond-Square are applied to create natural-looking terrain
3. Data give to the [marching cube](#marching-cube) part.

This implementation build upon the methods described in the research paper [Audio Spectrum-based Height-map Approach to Generate Multipurpose Procedural Terrains](https://www.researchgate.net/publication/320585047_Audio_Spectrum-based_Height-map_Approach_to_Generate_Multipurpose_Procedural_Terrains) by A. Aşkın and Özgür Ozan Sen

![World Generation without marching cube](./Screenshots/WorldGeneration4.png)


### Marching Cube
Marching cube is an algorith which aims at creating a mesh using values at each vertex of cubes dividing space. Theses values are then compared to a threshold value which tells if the cube vertex is 'on' or 'off', named cube indices.
The cube index is then used to look for vertex positions in a triangulation table use to form the triangles of the mesh defined by the values and the threshold.
I have use mainly three resources to make my own single threaded CPU version of the algorith which are the following:
- [Carleton University website](https://www.cs.carleton.edu/cs_comps/0405/shape/marching_cubes.html)
- [Marching cubes by Sebastian Lague](https://www.youtube.com/watch?v=M3iI2l0ltbE)
- [Web implementation of marching cubes based on Sebastian's video](https://www.youtube.com/watch?v=KvwVYJY_IZ4)

I have not implemented edge smoothing or interpolation as I liked the 'blocky' aspect of it and tried to focus on optimisation and multithreading even if I failed to get the expected result (parts of mesh missing and as slow as single threaded even if using all cpu cores)
![Partial sphere due to incorrect multithreading management](./Screenshots/SpherePart.png)
Partial sphere due to incorrect multithreading management
![Correct usage of CPU cores but same computing time](./Screenshots/Multithread.png)
Correct usage of CPU cores but same computing time
![What the sphere should look like](./Screenshots/FullSphere.png)
What the sphere should look like
![Comparison on CPU usage with single thread implementation](./Screenshots/SingleThread.png)
Comparison on CPU usage with single thread implementation

## Improvement
- Better audio : The balance is hard to find between procedural and melodic sound more pists could be explored.
- Audio buffer : The creation of an audio buffer has been tried to prevent any flickering of the sound. Sadly it complicates greatly transitions, multiples voices's management and create tempo issues as well. 
- Optimisation : while we are fluid most of the time, terrain generation espcially a custom like our one as a cost performance-wise, should try to use Unity job system and burst compiler in the future.

## Known Bug
When working with a terrain in Integrated scene, the values of gridDimensions X & Y on GridCreator script should be equal to heightMap resolution of the said terrain

## Technology
- Engine: **Unity** *v6000.0.58f2*

## Credit
Authors:
- DEVINE Vincent
- GOUPIL Kristian
- LISE Omaya

Project start:  03/10/2025 <br>
Project end: 14/11/2025

### Assets
- [Character - Unity Technologies](https://assetstore.unity.com/packages/essentials/starter-assets-thirdperson-updates-in-new-charactercontroller-pa-196526?srsltid=AfmBOopdG8VHqp3Fo8kroE2Cl3727aKIMhZLZameR2AFm6Vc3FSr50da)

### Specials Thanks
- BENGOUGAM Malek