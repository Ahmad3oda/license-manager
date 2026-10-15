# Streamliner V2 Client API Integration Guide

This document outlines the API endpoints and the **exact cryptographic steps** required for the Streamliner V2 client application (or any customer portal) to securely communicate with the License Manager Backend.

> [!IMPORTANT]
> The `.req` and `.lic` files are heavily secured. Plain JSON payloads will be rejected. The client **must** use the RSA and AES cryptographic procedures described below.

---

## 1. Generating and Submitting the `.req` File

To request a license, the client machine must generate a hardware signature, encrypt it, and send it to the `/register` endpoint.

### Step 1: Generate the MachineInfo JSON
Use WMI or another native API to extract the `ProcessorId` and `BaseboardId`.
```json
{
  "processorId": "1234ABCD",
  "baseboardId": "MB-987654321"
}
```

### Step 2: Encrypt with RSA Public Key
You must encrypt this JSON string using the server's public key with **OAEP-SHA256** padding. 

> [!CAUTION]
> Hardcode this exact Public Key in the Streamliner V2 application:
> `MIIBCgKCAQEAtOWnAzvKR9d7WBdYleIw9pO8EIA5CQ88i6P5DrmWsKw0AnHlAvJAv0IwPyJwD1Q3rkk+j1vrp2pDxMmBMXSjsWi6dRfqZGuBaeic0WR3WtVm7/9bjwPD2GE8mWmaKvNyA68KPzDQQ1mrl8hBQ/2BXUqD9rCXe1erD97e8BiFxTu7zXX2dGUqVCWHTGBQmsSbKWUtE0uIN68MFQ03vQ57H5J5Lg6UvNlgNdAmgKODeoEPLLeMNpVCPUMKj1k1C0+zhX2JTGgKjfHbeXrAjMfMBHX4qv3ZQf8Gcp+zanPaUeyM/AMAtOLveowBbDcW6sbLhvLkvmJYNbrGDAbccrdpeQIDAQAB`

**C# Implementation:**
```csharp
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

// Serialize Machine Info
var jsonBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { ProcessorId = "...", BaseboardId = "..." }));

// Encrypt
using var rsa = RSA.Create();
rsa.ImportRSAPublicKey(Convert.FromBase64String("MIIBCgKCAQEAtOWnAzvKR9d7WBdYleIw9pO8EIA5CQ88i6P5DrmWsKw0AnHlAvJAv0IwPyJwD1Q3rkk+j1vrp2pDxMmBMXSjsWi6dRfqZGuBaeic0WR3WtVm7/9bjwPD2GE8mWmaKvNyA68KPzDQQ1mrl8hBQ/2BXUqD9rCXe1erD97e8BiFxTu7zXX2dGUqVCWHTGBQmsSbKWUtE0uIN68MFQ03vQ57H5J5Lg6UvNlgNdAmgKODeoEPLLeMNpVCPUMKj1k1C0+zhX2JTGgKjfHbeXrAjMfMBHX4qv3ZQf8Gcp+zanPaUeyM/AMAtOLveowBbDcW6sbLhvLkvmJYNbrGDAbccrdpeQIDAQAB"), out _);
byte[] encryptedReqFile = rsa.Encrypt(jsonBytes, RSAEncryptionPadding.OaepSHA256);

// This is your reqFileBase64 payload
string reqFileBase64 = Convert.ToBase64String(encryptedReqFile);
```

### Step 3: Send POST Request
- **Endpoint:** `POST /api/LicenseRequests/register`
- **Payload:**
```json
{
  "clientName": "Company XYZ",
  "clientEmail": "admin@companyxyz.com",
  "productName": "Streamliner V2",
  "reqFileBase64": "ENCRYPTED_BASE64_STRING...",
  "requestSource": "API" 
}
```
**Success Response:** (The request is now Pending manual approval)
```json
{ "requestStatus": "Pending", "requestType": "Activate", "requestCode": "REQ-00001", "message": "..." }
```

---

## 2. Binding the Activation Key & Parsing the `.lic` File

Once the admin approves the request, the user receives an Activation Key via email. Streamliner V2 must bind this key to download and decrypt the final `.lic` file.

### Step 1: Generate the Machine Fingerprint Hash
The backend identifies the machine using a SHA-256 hash of the `ProcessorId` and `BaseboardId` concatenated with a pipe (`|`).

**C# Implementation:**
```csharp
string payload = $"{processorId}|{baseboardId}";
byte[] fingerprintBytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
string fingerprintBase64 = Convert.ToBase64String(fingerprintBytes);
```

### Step 2: Request the License Data
- **Endpoint:** `POST /api/Licenses/bind`
- **Payload:**
```json
{
  "activationKey": "ACT-12345",
  "machineFingerprint": "FINGERPRINT_BASE64_STRING..."
}
```
**Response:**
```json
{ "licenseData": "ENCRYPTED_AES_GCM_BLOB_BASE64..." }
```

### Step 3: Decrypt the `.lic` File
The returned `licenseData` is an **AES-256-GCM** encrypted blob. 
- **Encryption Key:** The exact 32-byte `fingerprintBytes` generated in Step 1.
- **Payload Structure:** `[12 bytes Nonce] + [Cipher Text] + [16 bytes Tag]`

**C# Implementation:**
```csharp
byte[] cipherTextBlob = Convert.FromBase64String(response.licenseData);

// Extract components
var nonce = new byte[12];
var tag = new byte[16];
var cipher = new byte[cipherTextBlob.Length - 28];

Buffer.BlockCopy(cipherTextBlob, 0, nonce, 0, 12);
Buffer.BlockCopy(cipherTextBlob, 12, cipher, 0, cipher.Length);
Buffer.BlockCopy(cipherTextBlob, 12 + cipher.Length, tag, 0, 16);

// Decrypt
var plainText = new byte[cipher.Length];
using (var aes = new AesGcm(fingerprintBytes, 16)) // fingerprintBytes = 32-byte key
{
    aes.Decrypt(nonce, cipher, tag, plainText);
}

// Result is the decrypted JSON License Contract!
string licenseJson = Encoding.UTF8.GetString(plainText);
```

The resulting `licenseJson` contains the final valid license constraints and expiration date, which Streamliner V2 should read to enforce its licensing!
