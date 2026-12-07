using System.Runtime.CompilerServices;

// The Milestone 5 (online co-op) editor tools live in their own assembly, which only compiles
// once the Netcode and Multiplayer Services packages are installed. They reuse the internal
// scene-building helpers of the earlier milestones.
[assembly: InternalsVisibleTo("EchoRun.Multiplayer.Editor")]
