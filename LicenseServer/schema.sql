CREATE TABLE IF NOT EXISTS licenses (
 key_hash TEXT PRIMARY KEY,
 product TEXT NOT NULL,
 device_id TEXT,
 created_at INTEGER NOT NULL,
 activated_at INTEGER,
 expires_at INTEGER,
 revoked INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_licenses_product ON licenses(product);
