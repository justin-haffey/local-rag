# LocalRAG LanceDB native boundary

This `cdylib` pins Rust 1.91.0, LanceDB 0.31.0, and Arrow 58.0.0 for
`x86_64-pc-windows-msvc`. `include/localrag_lancedb.h` is the ABI-v1 contract
and `Cargo.lock` is the reproducible dependency boundary.

The native library owns the LanceDB connection/runtime and exposes bounded,
callback-free C operations for readiness, Arrow IPC merge-upsert/delete,
vector/BM25/hybrid search, ownership verification, owned reset, optimization,
cancellation, result buffers, and errors. The versioned table uses a fixed
384-element `float32` vector, cosine IVF-Flat index, BM25 content index, and
LocalRAG schema/ownership metadata. Reset drops and recreates only the owned
table.

Build and package from the repository root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Build-LanceDbNative.ps1 `
  -Configuration Release `
  -OutputDirectory .\artifacts\native
```

The build is locked, produces a dependency/license inventory and hashed
manifest, and verifies the win-x64 PE plus every ABI export. Run `cargo test
--locked`, `cargo fmt -- --check`, and `cargo clippy --locked -- -D warnings`
before release. Native assets are installed with the host and are never
downloaded at runtime.
