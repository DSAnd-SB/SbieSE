## 📁 Directory Structure

For the application to function properly, the project relies on the following directory hierarchy under the root `SBP/` folder:

```text
SBP/                                # Root directory
├── SANDBOX/                        # Storage directory for sandbox containers
└── Service/                        # Service files and dependencies
    ├── SbieSE/                     # Application source code / binaries (this repository)
    ├── Sandboxie/                  # Sandboxie installation directory
    ├── BackupINI/                  # Backups of the Sandboxie.ini configuration file
    ├── Install/                    # Sandboxie installer storage
    ├── 7z.exe                      # 7-Zip command-line executable
    └── 7z.dll                      # 7-Zip library file
```

### 🚀 Setup & Deployment

1. Clone or extract this repository into `SBP/Service/SbieSE/`.
2. Place `7z.exe` and `7z.dll` into `SBP/Service/`.
3. Place the Sandboxie installer into `SBP/Service/Install/` (or install Sandboxie directly into `SBP/Service/Sandboxie/`).
4. Ensure `SANDBOX/` and `BackupINI/` directories exist (or allow the application to create them on first launch).
