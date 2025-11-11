# Task Backup Workflow

This repository now ships with a lightweight way to capture a zipped snapshot of the current code for any task and keep a traceable log entry.

## Create a snapshot

```powershell
.\Scripts\TaskBackup.ps1 -TaskName "Task 1" -Description "Login screen polish"
```

- The script zips the workspace (skipping `.git`, `bin`, `obj`, `.vs`, `Backups`, `packages`, `n8n`, `logs`) into the `Backups\` folder.
- A numbered entry is appended to `task_backup_log.txt` so you can see when the snapshot was taken, what it covers, and which archive file to pull from.
- If Git is available, the current `HEAD` hash is also captured to make revert operations even easier.

## Restore a snapshot

1. Pick the archive referenced in `task_backup_log.txt`.
2. Extract it to a safe temporary directory.
3. Copy the needed files back into your working tree (or create a new branch and replace the contents).

> Tip: Because the archives live under `Backups\` (ignored by Git), you can keep as many snapshots as needed without cluttering commits. Use descriptive task names so the archive names stay readable.
