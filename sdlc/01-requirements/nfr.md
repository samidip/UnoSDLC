# Non-Functional Requirements (Cross-Cutting)

**Owner**: Business Analyst · **Date**: 2026-12-04

These apply to **every** feature spec. Specs reference them instead of repeating them. Each
NFR is testable, and the layer that verifies it is listed. The constitution maps them to
technology.

## Platform reach (PLAT)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-PLAT-01 | Every R1 story works on iOS, Android, Windows, macOS, Linux, and current evergreen web browsers | Layer 5: test matrix |
| NFR-PLAT-02 | Layouts adapt to compact (phone), medium (tablet/small window), and expanded (desktop) widths without horizontal scrolling | Layer 3 mockups + Layer 5 screenshots |
| NFR-PLAT-03 | Behavior and data are consistent across platforms: the same account sees the same cart, orders, and favorites everywhere | Layer 5 |
| NFR-PLAT-04 | Desktop and Web support mouse, keyboard, and touch; mobile supports system back navigation | Layer 5 |

## Performance (PERF)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-PERF-01 | App shows meaningful content within 3 seconds of launch on a mid-range phone on a typical 4G connection | Layer 5 + Layer 7 |
| NFR-PERF-02 | Navigating between screens responds within 300 ms; scrolling stays smooth with 100+ menu items | Layer 5 |
| NFR-PERF-03 | Web build first meaningful content within 5 seconds on broadband | Layer 5 |

## Accessibility (A11Y)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-A11Y-01 | WCAG 2.2 AA on every platform | Layer 5 audit |
| NFR-A11Y-02 | All functionality usable with screen readers (VoiceOver, TalkBack, Narrator, Orca) and keyboard-only | Layer 5 |
| NFR-A11Y-03 | Text scales to 200% without truncating prices, quantities, or allergen info | Layer 3 + Layer 5 |
| NFR-A11Y-04 | Allergen, dietary, availability, and order-status information is never conveyed by color or icon alone | Layer 3 review |
| NFR-A11Y-05 | Light and dark themes both meet contrast requirements | Layer 3 tokens |

## Security and privacy (SEC)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-SEC-01 | Raw card data never enters the app; payment handled by tokenizing processor (minimal PCI scope) | Layer 4 review |
| NFR-SEC-02 | Credentials and session tokens stored only in each platform's secure storage | Layer 4 review |
| NFR-SEC-03 | All network traffic encrypted in transit | Layer 5 |
| NFR-SEC-04 | Personal data collected only when a story requires it; users can export and delete their data | Layer 5 |
| NFR-SEC-05 | Location used only with permission, only while the app is in use, never stored server-side without consent | Layer 5 |

## Reliability and offline (REL)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-REL-01 | Last-loaded menu, stores, and order history are viewable offline and labeled with "last updated" ([D-09](decisions.md)) | Layer 5 |
| NFR-REL-02 | Network failures show a clear, recoverable message with retry; no silent failures | Layer 5 |
| NFR-REL-03 | An order is never submitted or charged twice, even if the user taps repeatedly or the connection drops mid-submit | Layer 5 |
| NFR-REL-04 | Crash-free sessions ≥ 99.5% | Layer 7 |

## Localization (L10N)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-L10N-01 | All user-facing text externalized and localizable ([D-11](decisions.md)) | Layer 5 lint |
| NFR-L10N-02 | Dates, times, currency, and distances formatted for the user's locale | Layer 5 |

## Observability (OBS)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-OBS-01 | Each spec's Success Criteria (SC-xxx) has a corresponding named telemetry event or metric | Layer 7 |
| NFR-OBS-02 | Crash and error reports include app version, platform, and the screen/story in progress, with no personal data | Layer 7 |
| NFR-OBS-03 | Analytics respects the user's consent setting ([US-ACCT-06](../../specs/006-customer-account/spec.md)) | Layer 5 |

## Compliance (COMP)

| ID | Requirement | Verified by |
|---|---|---|
| NFR-COMP-01 | Meets Apple App Store, Google Play, and Microsoft Store policies (incl. in-app account deletion) | Layer 6 |
| NFR-COMP-02 | Allergen disclaimer shown wherever allergen info appears | Layer 5 |
