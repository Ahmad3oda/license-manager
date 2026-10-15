# License Manager

License Manager issues, binds, and revokes product licenses for Streamliner V2 (and other products). One license is permanently tied to one machine, one serial number, and one activation key.

Full rule set: [LicenseManager/BUSINESS_LOGIC.md](LicenseManager/BUSINESS_LOGIC.md)  
Client crypto and API steps: [LicenseManager/api_integration_guide.md](LicenseManager/api_integration_guide.md)

## Core rule

**1 License = 1 Machine Fingerprint = 1 Serial Number = 1 Activation Key**

A fingerprint is bound when a `.req` file is registered. That bond does not move. A new PC needs a new `.req`, a new serial, and a new activation key. The old license is left as-is (typically revoked and abandoned).

## License lifecycle

| Status | Meaning |
| --- | --- |
| `Pending` | Approved but not yet downloaded as a `.lic` file |
| `Running` | Bound; client may re-download if the fingerprint still matches |
| `Revoked` / `Expired` | Bind is blocked; the client must contact support or submit a renew request |

### Request (`POST /api/LicenseRequests/register`)

The API decrypts the `.req` file and reads `MachineFingerprintHash`.

- **New machine** (`ClientId` + `ProductId` + fingerprint unknown): new serial number and an `Activate` request in `Pending`.
- **Same machine, renewing:** if the issued license is `Pending` or `Running`, the request is rejected. If it is `Revoked` or `Expired`, a `Renew` request is created on the **same** serial.

### Approve (admin)

- **Activate:** new `IssuedLicense` in `Pending` with a new activation key.
- **Renew:** same activation key, new expiry from the contract, `IssuedLicenseHash` cleared, status back to `Pending` so the client can bind again.

### Bind (`POST /api/Licenses/bind`)

The client sends the activation key plus the current machine fingerprint.

- **`Pending`:** fingerprint must match the original request. On success the server writes the `.lic` hash, sets status to `Running`, and returns the file.
- **`Running`:** same fingerprint check; the `.lic` is regenerated. If an admin edited the contract, the stored hash may be empty and is recalculated on this download.
- **`Revoked` / `Expired`:** hard fail. No new keys or requests are created here.

### Contract edits (admin)

Updating JSON or expiry on a running license clears `IssuedLicenseHash`. The next successful bind rebuilds the `.lic` from the new contract.

### Typical outcomes

- **Unpaid / suspended:** admin sets `Revoked` → bind fails → after payment, admin sets `Running` → bind succeeds on the same key and fingerprint.
- **New PC:** old key fails fingerprint check. Client registers a new `.req` from the new machine.
- **Expiry:** client registers again with the same `.req`; the system files a `Renew` on the existing serial. After approval, bind with the **same** activation key.

## Client integration

`.req` and `.lic` payloads are encrypted. Plain JSON is rejected. Details and C# samples are in [api_integration_guide.md](LicenseManager/api_integration_guide.md).

1. **Build machine info** — `processorId` and `baseboardId` (WMI or equivalent).
2. **Write `.req`** — RSA-encrypt that JSON with the server public key using **OAEP-SHA256**. Send it as `reqFileBase64` to `POST /api/LicenseRequests/register` with client name, email, product name, and `requestSource: "API"`.
3. **Wait for approval** — the user receives an activation key (email).
4. **Fingerprint for bind** — SHA-256 of `processorId|baseboardId`, then Base64.
5. **Bind** — `POST /api/Licenses/bind` with `activationKey` and `machineFingerprint`. Response `licenseData` is **AES-256-GCM**: 12-byte nonce + ciphertext + 16-byte tag. The AES key is the raw 32-byte fingerprint hash. Decrypt to the license contract JSON.

## Repository

| Path | Role |
| --- | --- |
| `LicenseManager/LicenseManagerBackend` | ASP.NET Core API |
| `LicenseManager/LicenseManagerFrontendHost` | Static host for the admin UI (`wwwroot`) |
| `LicenseManager/ReqGeneratorNet` | Helper for request-file crypto |
| `LicenseManager/BUSINESS_LOGIC.md` | State machines and invariants |
| `LicenseManager/api_integration_guide.md` | Client register/bind crypto |
| `LicenseManager/README.Deployment.md` | Deploy URLs and validation scripts |

Local secrets belong in `appsettings.*.local.json` (gitignored), not in committed settings.

## Admin UI

<img width="1920" height="879" alt="image" src="https://github.com/user-attachments/assets/166f8b56-f2b8-4acb-9117-fc5b02ffb1d3" />

<img width="1920" height="878" alt="image" src="https://github.com/user-attachments/assets/c76e7473-a81b-478e-b639-7e8d19eed3f3" />

<img width="1920" height="876" alt="image" src="https://github.com/user-attachments/assets/7eb20d47-ad8e-409f-b69b-1c755ea7a708" />

<img width="1920" height="875" alt="image" src="https://github.com/user-attachments/assets/06ee1ca9-e556-45c1-84a3-ba5a6f94e264" />
<img width="1918" height="877" alt="image" src="https://github.com/user-attachments/assets/c79cea3b-e33b-4c40-8a72-0aeefdad3cf5" />
<img width="1919" height="877" alt="image" src="https://github.com/user-attachments/assets/30e1ee58-a7ee-4ed7-96ae-11a1f63a0607" />

<img width="1920" height="876" alt="image" src="https://github.com/user-attachments/assets/d87103eb-dc59-4784-a2fb-ba624425232a" />
<img width="1920" height="879" alt="image" src="https://github.com/user-attachments/assets/de968cc0-8812-4c76-910c-300c243f325d" />
<img width="1920" height="875" alt="image" src="https://github.com/user-attachments/assets/b1597f5b-70e0-4d2e-82d7-da5d60a24c48" />
<img width="1920" height="878" alt="image" src="https://github.com/user-attachments/assets/015afd28-693f-4468-8c1d-8d606e9af6c9" />
<img width="1919" height="875" alt="image" src="https://github.com/user-attachments/assets/c5f6d56d-7148-4f57-b194-75ace60c2b91" />

<img width="1920" height="875" alt="image" src="https://github.com/user-attachments/assets/1f0853ed-a9da-40b7-aa5d-3bb1680f479b" />
<img width="1920" height="876" alt="image" src="https://github.com/user-attachments/assets/eaa2edd5-4116-4e1c-a560-232e324f966e" />

<img width="1920" height="874" alt="image" src="https://github.com/user-attachments/assets/ece88234-74af-4958-9474-01d75abc648d" />
<img width="1920" height="880" alt="image" src="https://github.com/user-attachments/assets/7ec5335c-e6e5-4e5d-9548-970556ecfdb8" />

<img width="1920" height="878" alt="image" src="https://github.com/user-attachments/assets/cb327c3b-75c4-49e1-8889-6aa83494eedd" />

<img width="1920" height="874" alt="image" src="https://github.com/user-attachments/assets/dcd94a19-f9f5-4e06-95d5-6e502cd6987a" />
<img width="1920" height="874" alt="image" src="https://github.com/user-attachments/assets/b30b69a7-e002-47a8-93f2-1fbdf2601daf" />

<img width="1919" height="875" alt="image" src="https://github.com/user-attachments/assets/44a3f693-1eaa-48a0-8af1-bcaeec24fa2e" />
