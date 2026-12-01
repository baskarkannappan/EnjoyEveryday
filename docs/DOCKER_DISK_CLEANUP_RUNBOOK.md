# Docker Desktop Disk Cleanup & Compaction Runbook (Windows)

Use this guide whenever your **C: drive is running low on space** due to Docker Desktop images and WSL2 disk growth.

---

## ⚡ Quick 3-Step Cheat Sheet

### Step 1: Backup Database (100% Peace of Mind)
Before cleaning anything, ensure your local PostgreSQL database is safely backed up to disk:
```powershell
.\scripts\backup-db.cmd
```

---

### Step 2: Delete Old Docker Images & Build Cache
Run this in PowerShell to delete unused images and temporary layers.
*(This **strictly preserves** your database volume `postgres_data`)*:

```powershell
# Delete old, unused, and dangling container images
docker system prune -a

# Delete temporary build cache layers
docker builder prune -a -f
```
*(When prompted `Are you sure you want to continue? [y/N]`, type `y` and press Enter).*

---

### Step 3: Shrink the Virtual Disk (`.vhdx`) on C: Drive
Deleting images inside Docker does not automatically shrink the Windows file. Run this to reclaim the actual space on C: drive:

1. **Quit Docker Desktop**:
   * Right-click the Docker whale icon in your taskbar system tray $\rightarrow$ click **Quit Docker Desktop**.

2. **Shut down WSL**:
   In PowerShell, run:
   ```powershell
   wsl --shutdown
   ```

3. **Compact the virtual disk with DiskPart**:
   Open **PowerShell as Administrator** (or Command Prompt as Administrator) and run:
   ```cmd
   diskpart
   ```
   Inside the `DISKPART>` prompt, run these 3 lines:
   ```cmd
   select vdisk file="C:\Users\Baska\AppData\Local\Docker\wsl\data\ext4.vhdx"
   compact vdisk
   exit
   ```
   *(Note: If DiskPart says file not found, use `select vdisk file="C:\Users\Baska\AppData\Local\Docker\wsl\disk\docker_data.vhdx"`).*

---

### Step 4: Restart Your Database Container
Once compaction is finished:
1. Open **Docker Desktop** from the Windows Start menu.
2. In PowerShell, start your database:
   ```powershell
   docker compose up -d db
   ```

---

## 💡 The Permanent Fix: Move Docker to D: Drive
If you have a **D:** drive with plenty of space, you can stop Docker from ever using C: drive:

1. Open **Docker Desktop** $\rightarrow$ click **Settings (gear icon)** at the top.
2. Navigate to **Resources** $\rightarrow$ **Advanced** (or **Virtual disk limit**).
3. Under **Disk image location**, browse and choose a folder on your D: drive (e.g. `D:\Docker\`).
4. Click **Apply & Restart**. Docker will move the entire virtual hard drive to D:, permanently freeing up 20–50 GB on C: drive.
