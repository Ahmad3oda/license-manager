# License Manager - Business Logic Guide

This document serves as the absolute source of truth for the core business logic of the License Manager application. It outlines the strict rules, state machines, and lifecycles governing licenses, machines, and activation keys.

## The Core Tenet: The Immutable Bond
The entire system revolves around one strict, immutable rule:
**1 License = 1 Machine Fingerprint = 1 Serial Number = 1 Activation Key**

Once a machine fingerprint is linked to a Serial Number via a License Request, that relationship is permanent. 
- An Activation Key cannot be transferred to a new machine. 
- If a client gets a new PC, their old license must be revoked, and they must request a completely new license, resulting in a new Serial Number and new Activation Key.

---

## 1. Requesting a License (`RegisterAsync`)
When a client application uploads a `.req` file to request a license, the API decodes the file to extract the `MachineFingerprintHash`.

- **Scenario A (Brand New Machine):**
  If the system does not find a `ClientSerialNumber` matching the exact `ClientId`, `ProductId`, and `MachineFingerprintHash`, it generates a **new** Serial Number and creates a **new** `LicenseRequest` (Type: `Activate`) with `Status = "Pending"`.

- **Scenario B (Existing Machine, Renewing License):**
  If the machine's fingerprint *exactly matches* an existing Serial Number in the database, the system does **not** generate a new Serial Number. 
  Instead, it checks the status of the associated `IssuedLicense`:
  - If it is `Pending` or `Running`, the request is **hard rejected** ("A request is already sent" or "The license is currently active").
  - If it is `Revoked` or `Expired`, the system generates a **new** `LicenseRequest` (Type: `Renew`), linked to the **same** old Serial Number, and sets it to `"Pending"`.

---

## 2. Admin Approval (`ApproveAsync`)
When an administrator reviews and approves a `Pending` request in the dashboard:

- **Approving an `Activate` Request:**
  The system creates a brand new `IssuedLicense` in the `Pending` state and generates a brand new `ActivationKey`.

- **Approving a `Renew` Request:**
  Because the license already exists (it was previously Revoked/Expired), the system **updates** the existing `IssuedLicense`.
  - It retains the **exact same Activation Key**.
  - It updates the `ExpiryDate` to match the new contract.
  - It explicitly clears the `IssuedLicenseHash` (sets to empty string).
  - It changes the Status back to `Pending` so the client can download it again.

---

## 3. Client Binding & Downloading (`BindLicenseAsync`)
This is the most critical security juncture. When a client application submits its `ActivationKey` and `MachineFingerprint` to download the actual `.lic` file, the backend evaluates the `IssuedLicense` status:

- **If Status == `Pending` (Initial Download or Post-Renewal):**
  The system strictly compares the submitted fingerprint against the `MachineFingerprintHash` stored in the `LicenseRequest`.
  - **Mismatch:** Fails immediately with a 400 error.
  - **Match:** Generates the `.lic` file payload, calculates its SHA-256 hash, saves the hash to `IssuedLicenseHash`, changes the Status to `Running`, and returns the file.

- **If Status == `Running` (Re-downloading):**
  The exact same strict fingerprint verification occurs. 
  - **Match:** The system regenerates the `.lic` file. If the `IssuedLicenseHash` in the DB is empty (which happens if an admin edited the contract mid-cycle), the system calculates the new hash and saves it. It then returns the file.

- **If Status == `Revoked` or `Expired`:**
  The system hard-blocks the request. It does **not** attempt to manipulate keys or auto-generate requests. It simply returns an error instructing the client to contact support. (e.g. "The license has been revoked. Please contact support...").

---

## 4. Admin Edits to Contracts (`UpdateContractAsync`)
Admins have the ability to manually edit the JSON payload or expiration date of a contract associated with a `Running` license.

When this happens:
1. The `ContractData` and `ExpiryDate` are updated in the database.
2. The `IssuedLicenseHash` is explicitly wiped out (`string.Empty`).
3. Because the hash is empty, the very next time the client's software pings the `/bind` endpoint to re-download their license, the backend will generate the `.lic` payload using the newly edited contract, calculate the new hash, and save it.

---

## Example Scenarios

### Scenario 1: The Client Doesn't Pay (Suspension)
1. Admin changes license status to `Revoked`.
2. Client software attempts to ping the API using their Activation Key.
3. API sees `Revoked` and returns an exception (Access Denied).
4. Client pays the bill.
5. Admin changes the status back to `Running`.
6. Client software pings the API. The fingerprint verification passes, and the `.lic` file is successfully delivered.

### Scenario 2: The Client Gets a New PC
1. Client tries to use their old Activation Key on the new PC.
2. The API checks the new PC's fingerprint against the original `LicenseRequest` fingerprint.
3. It fails verification (400 Bad Request).
4. The client must generate a new `.req` file from the new PC and send it to the system.
5. This creates a brand new Serial Number and Activation Key specific to the new PC. The old license/key remains untouched and abandoned.

### Scenario 3: Expiration and Renewal
1. The license expires. Status is `Expired`.
2. Client app calls `/api/Licenses/request` with their `.req` file.
3. System recognizes the exact same fingerprint and Serial Number. It bypasses generating a new Serial, and submits a `Renew` request.
4. Admin approves it. The old `ActivationKey` is retained, status becomes `Pending`.
5. Client app calls `/api/Licenses/bind` with their old Activation Key. It passes fingerprint verification, status becomes `Running`, and they receive their newly extended `.lic` file.
