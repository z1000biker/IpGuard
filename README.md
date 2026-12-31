# IpGuard — πρωτότυπο / prototype v0.1

## Ελληνικά

Τοπική υπηρεσία Windows 11 που τραβάει δημόσιες λίστες κακόβουλων διευθύνσεων
και, όταν ενεργοποιήσεις τον αποκλεισμό, κόβει **εισερχόμενη και εξερχόμενη**
κίνηση προς και από αυτές, μέσω κανόνων του Windows Firewall. Δίγλωσσος
client (Ελληνικά/English) με βαθμολογία προστασίας, αποκλεισμούς ημέρας,
υγεία πηγών, τελευταίους αποκλεισμούς, έλεγχο IP και εξαιρέσεις.
Όλα τα δεδομένα μένουν τοπικά. Καμία τηλεμετρία, κανένας λογαριασμός.

Πηγές και επίπεδα:

- Spamhaus DROP και DROPv6 — επίπεδο αποκλεισμού, εισερχόμενη και εξερχόμενη.
- DShield (SANS ISC) — επίπεδο αποκλεισμού, εισερχόμενη και εξερχόμενη.
  Άδεια μη εμπορικής χρήσης.
- Emerging Threats compromised IPs — μόνο παρακολούθηση στο v0.1.
- Εθνικός Κατάλογος Αποκλεισμού Κακόβουλων Ιστοτόπων — μόνο καταμέτρηση
  ονομάτων χώρου στο v0.1. Ο αποκλεισμός DNS είναι επόμενο βήμα.

Ξεκινάει σε λειτουργία παρακολούθησης, χωρίς κανέναν κανόνα. Ο αποκλεισμός
ενεργοποιείται από τον client, που για αλλαγές θέλει εκτέλεση ως
διαχειριστής. Η υπηρεσία κρατάει τελευταία καλή έκδοση κάθε λίστας,
απορρίπτει λίστες με παράλογο πλήθος εγγραφών, εξαιρεί ιδιωτικά εύρη και
δικές σου εξαιρέσεις, και όταν σταματάει αφαιρεί τους κανόνες της.

Η βαθμολογία είναι διαφανής: ακρίβεια λιστών, φρεσκάδα δεδομένων, κάλυψη
απειλών και εκτεθειμένες θύρες, με αιτιολογία για κάθε μείωση. Δεν είναι
εγγύηση ασφάλειας.

Χτίσιμο και εγκατάσταση, σε PowerShell:

```
powershell -ExecutionPolicy Bypass -File ".\build.ps1"
powershell -ExecutionPolicy Bypass -File ".\install.ps1"
powershell -ExecutionPolicy Bypass -File ".\uninstall.ps1"
```

Το install και το uninstall θέλουν PowerShell ως διαχειριστής. Δοκιμή χωρίς
εγκατάσταση: `IpGuard.Service.exe --once` κατεβάζει τις λίστες και τυπώνει
κατάσταση σε JSON, χωρίς κανόνες. `--console` τρέχει την υπηρεσία σε
παράθυρο για αποσφαλμάτωση.

Όρια του v0.1, ειλικρινά: οι κανόνες γράφονται στο Windows Firewall σε
κομμάτια, όχι ακόμη απευθείας στο WFP. Οι αποκλεισμοί μετριούνται από το
αρχείο καταγραφής του τείχους, που το install ενεργοποιεί για απορριφθείσες
συνδέσεις. Ο κώδικας δεν είναι υπογεγραμμένος, οπότε το SmartScreen θα
προειδοποιήσει. Δεν έχει δοκιμαστεί ακόμη σε πραγματικό Windows 11.

## English

A local Windows 11 service that pulls public malicious-address lists and,
once you enable blocking, cuts **inbound and outbound** traffic to and from
them through Windows Firewall rules. Bilingual client (Greek/English) with a
protection rating, blocks today, feed health, recent blocks, IP check and
allowlist. All data stays local. No telemetry, no account.

Feeds and tiers:

- Spamhaus DROP and DROPv6 — block tier, inbound and outbound.
- DShield (SANS ISC) — block tier, inbound and outbound. Non-commercial licence.
- Emerging Threats compromised IPs — monitor only in v0.1.
- Greek National Catalogue of Malicious Websites — domain counting only in
  v0.1. DNS blocking is the next step.

It starts in monitor mode with no rules. Blocking is enabled from the
client, which needs administrator rights for changes. The service keeps the
last good copy of every list, rejects lists with implausible entry counts,
excludes private ranges and your own exceptions, and removes its rules when
it stops.

The rating is transparent: list accuracy, data freshness, threat coverage
and exposed ports, with a reason for every deduction. It is not a guarantee
of safety.

Build and install, in PowerShell:

```
powershell -ExecutionPolicy Bypass -File ".\build.ps1"
powershell -ExecutionPolicy Bypass -File ".\install.ps1"
powershell -ExecutionPolicy Bypass -File ".\uninstall.ps1"
```

Install and uninstall need an administrator PowerShell. Test without
installing: `IpGuard.Service.exe --once` downloads the lists and prints
status as JSON, creating no rules. `--console` runs the service in a window
for debugging.

Honest v0.1 limits: rules are written to Windows Firewall in chunks, not yet
directly to WFP. Blocks are counted from the firewall log, which install
enables for dropped connections. The code is unsigned, so SmartScreen will
warn. It has not yet been tested on a real Windows 11 machine.
