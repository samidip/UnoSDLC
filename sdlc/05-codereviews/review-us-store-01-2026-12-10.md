# Code review: US-STORE-01 — Find nearby stores

**Date:** 2026-12-10  
**Work item:** WI-STORE-01  
**Disposition:** Incomplete — finding remains open and platform evidence is missing.

## Scope

Reviewed the current StorePicker location consent, nearby fallback, platform permission service,
store status presentation and story tests against STORE-FR-001/002/004 and US-STORE-01.
[Shared evidence and limits](README.md#shared-evidence-remaining-built-stories-2026-12-10).

## Findings

### Medium — A cached grant masks location services being switched off

**Location:** [GeolocatorLocationService.cs:50](../../src/HearthCrumb/Infrastructure/Platform/Location/GeolocatorLocationService.cs#L50),
[GeolocatorLocationService.cs:95](../../src/HearthCrumb/Infrastructure/Platform/Location/GeolocatorLocationService.cs#L95),
[StorePickerItems.cs:44](../../src/HearthCrumb/Presentation/Stores/StorePickerItems.cs#L44)  
**References:** US-STORE-01 location-services-off edge case, STORE-FR-001/002

Once this service records a session grant, subsequent permission checks return Granted without
checking the OS. If the customer disables location services while the app remains alive, a new
picker still enters Nearby mode; a failed location request falls back to cached coordinates or
alphabetical results instead of showing the services-off help. Preserve the no-repeat-prompt
policy but recheck current services/permission where supported; test grant, disable in OS settings,
reopen picker and re-enable on the affected platforms.

## Evidence and limits

Reviewed consent and location code, nearby and status rules, and story test source. The shared
targeted runs passed 123 Core and 48 Data tests across eight stories. No actual OS permission,
location settings, device, accessibility or runtime checks were executed.
