# Online License Protection

Cloudflare Worker + D1 reference backend and reusable .NET Framework 4.8 client.

## Included
- Cryptographically random license keys; only SHA-256 key hashes are stored.
- Product-scoped licenses bound to the first installation ID.
- Admin create, revoke, and device-reset endpoints.
- Client activate and validate endpoints.
- No admin token is embedded in the DLL.

## Device binding limitation
The client stores a random installation GUID at %LOCALAPPDATA%\Dzung16\<product>\device.id. It avoids collecting a hardware fingerprint, but copying that file can clone the installation identity. Deleting it creates a new ID and requires an admin reset. This is per-install binding, not tamper-proof hardware attestation.

## Deploy (owner action required)
1. Create a Cloudflare account and install Wrangler.
2. Run: wrangler d1 create gta-mod-licenses
3. Put the returned database_id in wrangler.toml.
4. Run: wrangler d1 execute gta-mod-licenses --remote --file=schema.sql
5. Set secret: wrangler secret put ADMIN_TOKEN
6. Deploy: wrangler deploy
7. Keep ADMIN_TOKEN out of DLLs and source control.

## API (POST JSON)
- /v1/admin/create (Bearer ADMIN_TOKEN): {"product":"AbvipAutoLed","expiresAt":null}; plaintext key is returned once.
- /v1/admin/revoke (Bearer ADMIN_TOKEN): {"key":"ABV-..."}
- /v1/admin/reset-device (Bearer ADMIN_TOKEN): {"key":"ABV-..."}
- /v1/activate: {"key":"ABV-...","product":"AbvipAutoLed","deviceId":"install-guid"}
- /v1/validate: same body; only the bound device succeeds.

## Client integration
Add Licensing/LicenseClient.cs to a mod project and reference System.Web.Extensions. Configure the deployed Worker URL and product ID. Call network operations off the GTA game tick; never block the game thread. The client is not wired into AbvipAutoLed yet because a live Worker URL and D1 database have not been deployed.

## Before commercial release
Add rate limiting, audit logs, a customer/admin dashboard, and a documented recovery process. Client-side checks can be patched by a determined attacker; this reduces casual sharing but cannot guarantee anti-tamper protection.
