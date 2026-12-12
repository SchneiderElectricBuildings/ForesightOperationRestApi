# Safety and legal information

This page carries the legal and safety information that Schneider Electric publishes in the
EcoStruxure&trade; Foresight Operation system guides, applied to the REST API and to the
applications you build with it. The REST API can write values and force points on a live building
management system, so the safety messages below apply to every client that uses it.

Use of the API is governed by the
[Schneider Electric API & Developer Terms of Use](TERMS-OF-USE.md).

## Legal information

The information provided in this document contains general descriptions, technical characteristics
and/or recommendations related to products/solutions.

This document is not intended as a substitute for a detailed study or operational and site-specific
development or schematic plan. It is not to be used for determining suitability or reliability of
the products/solutions for specific user applications. It is the duty of any such user to perform or
have any professional expert of its choice (integrator, specifier or the like) perform the
appropriate and comprehensive risk analysis, evaluation and testing of the products/solutions with
respect to the relevant specific application or use thereof.

The Schneider Electric brand and any trademarks of Schneider Electric SE and its subsidiaries
referred to in this document are the property of Schneider Electric SE or its subsidiaries. All
other brands may be trademarks of their respective owner.

Schneider Electric reserves the right to make changes or updates with respect to or in the content
of this document or the format thereof, at any time without notice.

To the extent permitted by applicable law, no responsibility or liability is assumed by Schneider
Electric and its subsidiaries for any errors or omissions in the informational content of this
document, as well as any non-intended use or misuse of the content thereof.

The copyright and license terms of the materials in this repository are set out in the
[README](README.md#license) and in [LICENSE](LICENSE).

## Safety information

### Hazard categories

The following special messages may appear throughout this documentation to warn of potential
hazards or to call attention to information that clarifies or simplifies a procedure.

Table – Safety message categories

| Message | Meaning |
| --- | --- |
| DANGER | Indicates a hazardous situation which, if not avoided, will result in death or serious injury. |
| WARNING | Indicates a hazardous situation which, if not avoided, could result in death or serious injury. |
| CAUTION | Indicates a hazardous situation which, if not avoided, could result in minor or moderate injury. |
| NOTICE | Is used to address practices not related to physical injury. |

### Please note

Electrical equipment should be installed, operated, serviced, and maintained only by qualified
personnel. No responsibility is assumed by Schneider Electric for any consequences arising out of
the use of this material.

A qualified person is one who has skills and knowledge related to the construction, installation,
and operation of electrical equipment and has received safety training to recognize and avoid the
hazards involved.

## General cybersecurity information

> [!WARNING]
> **POTENTIAL COMPROMISE OF SYSTEM AVAILABILITY, INTEGRITY, AND CONFIDENTIALITY**
>
> Use cybersecurity best practices to help prevent unauthorized access to the software.
>
> **Failure to follow these instructions can result in death, serious injury, equipment damage, or
> permanent loss of data.**

In recent years, the growing number of networked machines and production plants has seen a
corresponding increase in the potential for cyber threats, such as unauthorized access, data
breaches, and operational disruptions. You must, therefore, consider all possible cybersecurity
measures to help protect assets and systems against such threats.

To help keep your Schneider Electric products secure and protected, it is in your best interest to
implement the cybersecurity best practices as described in the Cybersecurity Best Practices
document, and the REST API practices in [Configuration and Hardening](docs/configuration-and-hardening.md)
and [SECURITY.md](SECURITY.md).

## Safety precautions

During development or use of an application that uses the REST API, pay attention to all safety
messages that occur in the software and that are included in the documentation. The following
safety messages apply to the REST API and to applications built with it in their entirety.

> [!WARNING]
> **UNINTENDED EQUIPMENT OPERATION**
>
> - Do not use the software or devices for critical control or protection applications where human
>   or equipment safety relies on the operation of the control action.
> - Do not use the software to control time-critical functions.
> - Do not use the software to control remote equipment without proper access control and status
>   feedback.
>
> **Failure to follow these instructions can result in death or serious injury, or equipment
> damage.**

> [!WARNING]
> **INACCURATE DATA RESULTS**
>
> - Do not incorrectly configure the software or the devices.
> - Do not base your maintenance or service actions solely on messages and information displayed by
>   the software.
> - Do not rely solely on software messages and reports to determine if the system is functioning
>   correctly or meeting all applicable standards and requirements.
> - Consider the implications of unanticipated transmission delays or failures of communications
>   links.
>
> **Failure to follow these instructions can result in death, serious injury, equipment damage, or
> permanent loss of data.**

### Writes and forces from an application

A write or a force through the REST API changes the live system exactly as the same change made in
WorkStation does. Verify that your application writes the intended value to the intended point,
read the value back, and release every force your application sets, as described in
[Objects, Values and Writes](docs/objects-values-and-writes.md) and
[Force and Unforce](docs/force-and-unforce.md).

> [!WARNING]
> **UNINTENDED EQUIPMENT OPERATION**
>
> - Always verify that an application that writes or forces values works as expected against a test
>   system before you connect it to an operational system.
> - Always verify that changes to such an application work as expected before you run them against
>   an operational system.
> - Always verify, after the application has run, that all targeted servers, controllers, associated
>   equipment, and the entire system operate as expected.
>
> **Failure to follow these instructions can result in death, serious injury, or equipment damage.**
