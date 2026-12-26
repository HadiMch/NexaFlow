# Profile Photo Storage Maintenance

- Profile images are stored outside the public web root.
- Database records contain photo identifiers, not image bytes.
- Successful replacements and removals attempt immediate file cleanup.
- Ambiguous database failures preserve files to avoid broken references.
- Reconcile-ProfilePhotos.ps1 identifies unreferenced JPEG files older
  than 48 hours.
- Report-only mode is the default.
- Before quarantine, stop every API instance and other process capable
  of writing profile photos.
- Verify that the selected PostgreSQL database belongs to the selected
  storage directory. Shared storage across independent databases is
  not supported by this maintenance procedure.
- Back up the database and storage before maintenance.
- Quarantined files must be reviewed before permanent deletion.
- Restrict storage and quarantine directory permissions to authorized
  application and maintenance identities.
- Never expose storage or quarantine directories through static files.
- Database and photo storage backups must be coordinated.
- Automatic online orphan deletion is intentionally disabled.

The maintenance script requires the PostgreSQL psql client.
Database credentials must not be committed to the repository.
