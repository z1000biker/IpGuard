# IpGuard

Τοπική προστασία με λίστες αποκλεισμού IP για τα Windows 11. Μια υπηρεσία των Windows κατεβάζει γνωστές λίστες αποκλεισμού και αποκλείει την κίνηση **εισερχόμενη και εξερχόμενη** προς τα καταγεγραμμένα εύρη μέσω κανόνων του Windows Firewall. Ένας δίγλωσσος πελάτης Ελληνικών/Αγγλικών εμφανίζει μια βαθμολογία προστασίας, τις ροές και τους πρόσφατους αποκλεισμούς.

![Πελάτης IpGuard](docs/screenshot.png)

## Τι αποκλείει

| Ροή | Επίπεδο | Κατεύθυνση |
|---|---|---|
| Spamhaus DROP / DROPv6 | Αποκλεισμός | Εισερχόμενη + Εξερχόμενη |
| DShield κορυφαίοι επιτιθέμενοι (SANS) | Αποκλεισμός | Εισερχόμενη + Εξερχόμενη |
| Emerging Threats παραβιασμένοι κεντρικοί υπολογιστές (Proofpoint) | Αποκλεισμός | Εισερχόμενη + Εξερχόμενη |
| Ελληνικός εθνικός κατάλογος κακόβουλων ιστοτόπων | Παρακολούθηση | Καταμετράται, δεν αποκλείεται |

Η παρακολούθηση σημαίνει ότι οι συνδέσεις προς τις καταγεγραμμένες διευθύνσεις καταγράφονται στο ιστορικό, αλλά δεν απορρίπτονται. Χρησιμοποιείται εκεί όπου ένας ψευδής αποκλεισμός θα έκανε περισσότερη ζημιά από καλό (βλ. παρακάτω).

## Οι λίστες αποκλεισμού, με απλά λόγια

Δεν είναι όλες οι λίστες αποκλεισμού το ίδιο πράγμα. Ορισμένες καταγράφουν εύρη διευθύνσεων που δεν έχουν ποτέ νόμιμη χρήση· άλλες καταγράφουν μεμονωμένους κεντρικούς υπολογιστές που έχουν παραβιαστεί ή απλώς αναφέρθηκαν για κάτι. Το IpGuard αντιμετωπίζει την κάθε μία ανάλογα με το πόσο εμπιστεύεται την καταγραφή.

- **Spamhaus DROP / DROPv6** — εύρη διευθύνσεων που έχουν «καταληφθεί» ή χρησιμοποιούνται εξ ολοκλήρου από εγκληματικές επιχειρήσεις: δίκτυα που έχουν κλαπεί από τον νόμιμο κάτοχό τους ή που δημιουργήθηκαν για να φιλοξενούν κακόβουλο λογισμικό, υποδομές διοίκησης και ελέγχου και απάτη. Τίποτα νόμιμο δεν ζει εκεί, γι' αυτό αποκλείεται εξ ολοκλήρου, και προς τις δύο κατευθύνσεις. Το DROPv6 είναι η αντίστοιχη λίστα για διευθύνσεις IPv6.
- **DShield κορυφαίοι επιτιθέμενοι (SANS)** — διευθύνσεις που παρατηρήθηκαν πρόσφατα να σαρώνουν ή να επιτίθενται σε πολλά συστήματα, όπως αναφέρονται από το δίκτυο αισθητήρων του SANS Internet Storm Center. Αυτοί είναι ενεργοί επιτιθέμενοι, γι' αυτό αποκλείονται.
- **Emerging Threats παραβιασμένοι κεντρικοί υπολογιστές (Proofpoint)** — μεμονωμένοι κεντρικοί υπολογιστές που είναι γνωστό ότι έχουν παραβιαστεί και χρησιμοποιούνται για επιθέσεις. Αποκλείονται επίσης.
- **Ελληνικός εθνικός κατάλογος κακόβουλων ιστοτόπων** — ο επίσημος κατάλογος που τηρείται σύμφωνα με τον ν. 5086/2024 άρθρο 4Α, με ιστοτόπους που έχουν κριθεί παράνομοι (τυχερά παιχνίδια χωρίς άδεια, απάτη και παρόμοια). Το IpGuard τον παρακολουθεί αντί να τον αποκλείει: μια καταγραφή μπορεί να μοιράζεται μια διεύθυνση με νόμιμους ιστοτόπους σε κοινόχρηστη φιλοξενία, και ορισμένες καταγραφές αφορούν ιστοτόπους που είναι παράνομοι αλλά όχι επικίνδυνοι για τον υπολογιστή σας. Η παρακολούθηση σάς επιτρέπει να βλέπετε τις συνδέσεις χωρίς να σπάει τίποτα.

### Γιατί διαφέρουν οι βαθμίδες

Ο αποκλεισμός είναι μια σκληρή ενέργεια: οτιδήποτε βρίσκεται στη διεύθυνση γίνεται απρόσιτο. Αξίζει τον κόπο μόνο όταν η καταγραφή είναι σχεδόν βέβαιο ότι είναι κακόβουλη και τίποτα νόμιμο δεν μοιράζεται τη διεύθυνση. Οι λίστες παρακολούθησης εξακολουθούν να έχουν αξία ως σήμα — σας λένε ότι κάτι στον υπολογιστή σας μίλησε με μια καταγεγραμμένη διεύθυνση — χωρίς τον κίνδυνο να σπάσουν νόμιμες υπηρεσίες.

## Εγκατάσταση

Κατεβάστε το πρόγραμμα εγκατάστασης από τις [εκδόσεις](../../releases) και εκτελέστε το. Απαιτείται αναβάθμιση δικαιωμάτων διαχειριστή: το IpGuard εγκαθιστά μια υπηρεσία των Windows και κανόνες τείχους προστασίας. Κατά την απεγκατάσταση, η υπηρεσία και όλοι οι κανόνες του IpGuard αφαιρούνται.

## Δημιουργία από τον πηγαίο κώδικα

Απαιτείται το .NET 8 SDK και το WiX 5.0.2 (`dotnet tool install --global wix --version 5.0.2`). Το WiX v6 και οι νεότερες εκδόσεις απαιτούν αποδοχή της EULA του Open Source Maintenance Fee.

```powershell
dotnet build -c Release
dotnet publish src/IpGuard.Service -c Release -r win-x64 --self-contained false
./installer/build.ps1 -Version 1.0.0
```

## Πώς λειτουργεί

- Η υπηρεσία κατεβάζει κάθε ροή σύμφωνα με το δικό της πρόγραμμα και κρατά το τελευταίο αντίγραφο που λειτουργούσε, ώστε μια αποτυχία δικτύου να μην αφήνει ποτέ τον υπολογιστή απροστάτευτο.
- Τα εύρη συγχωνεύονται, συμπτύσσονται και γράφονται σε κανόνες του Windows Firewall με το πρόθεμα `IpGuard-`. Κανένας άλλος κανόνας δεν αγγίζεται.
- Η ενεργοποιημένη καταγραφή απορριφθεισών συνδέσεων του τείχους προστασίας τροφοδοτεί το ιστορικό πρόσφατων αποκλεισμών στον πελάτη.
- Η βαθμολογία προστασίας αντικατοπτρίζει ποιες ροές είναι ενεργές και πόσο πρόσφατα ενημερώθηκαν.

## Απόρρητο

Το IpGuard δεν στέλνει τίποτα πουθενά. Οι μόνες εξερχόμενες συνδέσεις που κάνει είναι οι λήψεις των λιστών αποκλεισμού. Το ιστορικό αποκλεισμών παραμένει στον τοπικό υπολογιστή.

## Άδεια χρήσης

MIT — δείτε το [LICENSE](LICENSE).

## Υπογραφή κώδικα

Δείτε το [CODE_SIGNING.md](CODE_SIGNING.md).

---

# IpGuard

Local IP blocklist guard for Windows 11. A Windows service downloads
well-known blocklists and blocks traffic **inbound and outbound** to listed
ranges through Windows Firewall rules. A bilingual Greek/English client
shows a protection rating, the feeds, and recent blocks.

![IpGuard client](docs/screenshot.png)

## What it blocks

| Feed | Tier | Direction |
|---|---|---|
| Spamhaus DROP / DROPv6 | Block | Inbound + Outbound |
| DShield top attackers (SANS) | Block | Inbound + Outbound |
| Emerging Threats compromised hosts (Proofpoint) | Block | Inbound + Outbound |
| Greek national catalogue of malicious websites | Monitor | Counted, not blocked |

Monitor means connections to listed addresses are recorded in history but
not dropped. It is used where a false block would do more harm than good
(see below).

## The blocklists, explained

Not all blocklists are the same thing. Some list address ranges that have no
legitimate use at all; others list individual hosts that have been
compromised, or merely reported for something. IpGuard treats each according
to how much it trusts the listing.

- **Spamhaus DROP / DROPv6** — address ranges that have been "hijacked" or are
  used entirely by criminal operations: netblocks stolen from their
  legitimate owner, or set up to host malware, command-and-control and fraud.
  Nothing legitimate lives there, so it is blocked outright, both ways.
  DROPv6 is the IPv6 equivalent.
- **DShield top attackers (SANS)** — addresses recently seen scanning or
  attacking many systems, as reported by the SANS Internet Storm Center
  sensor network. These are active attackers, so they are blocked.
- **Emerging Threats compromised hosts (Proofpoint)** — individual hosts
  known to be compromised and used for attacks. Also blocked.
- **Greek national catalogue of malicious websites** — the official catalogue
  kept under law 5086/2024 article 4A, of websites found unlawful (unlicensed
  gambling, fraud and the like). IpGuard monitors it rather than blocking:
  a listing may share an address with legitimate sites on shared hosting, and
  some listings are unlawful but not dangerous to your machine. Monitoring
  lets you see connections without breaking anything.

### Why the tiers differ

Blocking is a blunt action: everything at the address becomes unreachable.
It is worth it only when the listing is almost certainly malicious and nothing
legitimate shares the address. Monitor lists still have value as a signal —
they tell you something on your machine talked to a listed address — without
the risk of breaking legitimate services.

## Install

Download the installer from [releases](../../releases) and run it. Administrator
elevation is required: IpGuard installs a Windows service and firewall
rules. Uninstalling removes the service and all IpGuard rules.

## Build from source

Requires the .NET 8 SDK and WiX 5.0.2 (`dotnet tool install --global wix --version 5.0.2`). WiX v6 and later require accepting the Open Source Maintenance Fee EULA.

```powershell
dotnet build -c Release
dotnet publish src/IpGuard.Service -c Release -r win-x64 --self-contained false
./installer/build.ps1 -Version 1.0.0
```

## How it works

- The service downloads each feed on its own schedule and keeps the last
  working copy, so a network failure never leaves the machine unprotected.
- Ranges are merged, collapsed and written to Windows Firewall rules prefixed
  `IpGuard-`. No other rules are touched.
- Firewall dropped-connection logging feeds the recent-blocks history in the
  client.
- The protection rating reflects which feeds are active and how recently they
  updated.

## Privacy

IpGuard sends nothing anywhere. The only outbound connections it makes are
the blocklist downloads. Block history stays on the local machine.

## Licence

MIT — see [LICENSE](LICENSE).

## Code signing

See [CODE_SIGNING.md](CODE_SIGNING.md).
