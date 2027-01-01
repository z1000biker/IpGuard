<p align="center"><img src="assets/ipguard-logo.png" alt="IpGuard logo" width="96"></p>

# IpGuard

Τοπική προστασία με λίστες αποκλεισμού IP για τα Windows 11. Μια υπηρεσία των Windows κατεβάζει γνωστές λίστες αποκλεισμού και κόβει την **εισερχόμενη και εξερχόμενη** κίνηση προς και από τα καταγεγραμμένα εύρη μέσω κανόνων του Windows Firewall. Το δίγλωσσο πρόγραμμα στα Ελληνικά και στα Αγγλικά δείχνει μια βαθμολογία προστασίας, την κατάσταση κάθε λίστας και τους πρόσφατους αποκλεισμούς.

<br>![Το πρόγραμμα IpGuard](docs/screenshot.png)

## Τι είναι και τι δεν είναι το IpGuard

Το IpGuard **δεν είναι πρόγραμμα προστασίας από ιούς**: δεν σαρώνει αρχεία, δεν αφαιρεί κακόβουλο λογισμικό και δεν ανιχνεύει ιούς. Ούτε αντικαθιστά το τείχος προστασίας των Windows. Το Windows Firewall εξακολουθεί να φιλτράρει τα πακέτα με κανόνες που του δίνει το IpGuard από τις λίστες αποκλεισμού ενώ οι τομείς του ελληνικού καταλόγου αποκλείονται μέσω του αρχείου hosts.

Είναι μια τοπική προστασία με λίστες αποκλεισμού IP, στο πνεύμα του PeerGuardian για τα σύγχρονα Windows: καλύπτει ένα κενό καθώς το Windows Firewall και το Defender δεν κόβουν από μόνα τους τις συνδέσεις προς εύρη του διαδικτύου που είναι γνωστά ως κακόβουλα. Αυτό ισχύει ιδίως για εξερχόμενες συνδέσεις προς υποδομές διοίκησης και ελέγχου ή προς υποδομές κυβερνοεγκλήματος. Κόβει κακόβουλες εισερχόμενες συνδέσεις όπως σαρώσεις και επιθέσεις από καταγεγραμμένα εύρη. Κόβει επίσης εξερχόμενες συνδέσεις όταν κακόβουλο ή ανεπιθύμητο λογισμικό προσπαθεί να επικοινωνήσει με καταγεγραμμένα εύρη.

Δεν σταματά τα ανεπιθύμητα μηνύματα ηλεκτρονικού ταχυδρομείου. Η Spamhaus είναι γνωστή για τις λίστες της κατά των ανεπιθύμητων μηνυμάτων αλλά η λίστα DROP αφορά εύρη δικτύων που έχουν καταληφθεί και δεν φιλτράρει τα εισερχόμενα μηνύματα. Δεν δίνει γενική προστασία από ιστοτόπους παραπλάνησης επειδή αποκλείονται μόνο οι τομείς του ελληνικού εθνικού καταλόγου μέσω του αρχείου hosts. Δεν εξετάζει το περιεχόμενο της κίνησης και δεν αντικαθιστά τις ενημερώσεις ή το πρόγραμμα προστασίας από ιούς ή το τείχος προστασίας του δρομολογητή.

## Τι αποκλείει

| Λίστα | Ενέργεια | Κατεύθυνση |
|---|---|---|
| Spamhaus DROP / DROPv6 | Αποκλεισμός | Εισερχόμενη + Εξερχόμενη |
| DShield πιο ενεργοί επιτιθέμενοι (SANS) | Αποκλεισμός | Εισερχόμενη + Εξερχόμενη |
| Emerging Threats παραβιασμένοι υπολογιστές (Proofpoint) | Αποκλεισμός | Εισερχόμενη + Εξερχόμενη |
| Ελληνικός εθνικός κατάλογος κακόβουλων ιστοτόπων | Αποκλεισμός | Τομείς μέσω αρχείου hosts |

Με τις λίστες Spamhaus και DShield και Emerging Threats το IpGuard κόβει τις συνδέσεις προς και από τις διευθύνσεις IP που περιέχουν τόσο τις εισερχόμενες όσο και τις εξερχόμενες και αυτό γίνεται με κανόνες του Windows Firewall. Ο ελληνικός κατάλογος λειτουργεί αλλιώς καθώς οι τομείς του γράφονται σε ειδικά σημειωμένη ενότητα του αρχείου hosts των Windows ώστε να μην ανοίγουν οι καταγεγραμμένοι κακόβουλοι ή παραπλανητικοί ιστότοποι και να μην παρασύρονται νόμιμοι ιστότοποι που βρίσκονται στην ίδια διεύθυνση σε κοινόχρηστη φιλοξενία.

## Τι προστασία δίνει στην πράξη  

Σε επαληθευμένη εκτέλεση στις 31 Δεκεμβρίου 2026 η λίστα Spamhaus DROP είχε 1.766 εύρη και η DROPv6 είχε 91 εύρη ενώ η DShield είχε 20 διευθύνσεις και η Emerging Threats είχε 1.859 διευθύνσεις. Συνολικά αποκλείονταν περίπου 3.736 καταγεγραμμένα εύρη και διευθύνσεις τόσο για εισερχόμενες όσο και για εξερχόμενες συνδέσεις. Ξεχωριστά οι τομείς του ελληνικού καταλόγου αποκλείονταν μέσω του αρχείου hosts ώστε οι αντίστοιχοι ιστότοποι να μην ανοίγουν.  

Η προστασία αφορά συνδέσεις προς και από γνωστές κακόβουλες υποδομές. Κόβει εισερχόμενες σαρώσεις και επιθέσεις από καταγεγραμμένες διευθύνσεις και κόβει εξερχόμενες συνδέσεις όταν κακόβουλο λογισμικό προσπαθεί να μιλήσει με υποδομή διοίκησης και ελέγχου. Στη λειτουργία παρακολούθησης δεν κόβεται τίποτα μέχρι να ενεργοποιηθεί ο αποκλεισμός. Το IpGuard δεν ελέγχει αρχεία και δεν σταματά ιούς ή ανεπιθύμητα μηνύματα ηλεκτρονικού ταχυδρομείου ούτε προστατεύει από σελίδα παραπλάνησης που έχει ήδη ανοίξει.  

### Πώς βγαίνει η βαθμολογία  

Η βαθμολογία από 0 έως 100 είναι σταθμισμένος μέσος όρος με ακρίβεια 35% και φρεσκάδα 25% και κάλυψη 25% και έκθεση 15%. Η ακρίβεια είναι ο μέσος όρος της ακρίβειας των λιστών αποκλεισμού. Η φρεσκάδα πέφτει όταν μια λίστα είναι παλαιότερη από το διάστημα ανανέωσής της. Η κάλυψη ανεβαίνει όταν φορτώνονται περισσότερες λίστες και όταν υπάρχει κάλυψη IPv6 και όταν ο αποκλεισμός είναι ενεργοποιημένος ενώ η λειτουργία παρακολούθησης χάνει βαθμούς. Η έκθεση πέφτει κατά 15 βαθμούς για κάθε ανοικτή θύρα ακρόασης που θεωρείται επικίνδυνη ανάμεσα στις 21 και 23 και 135 και 139 και 445 και 1433 και 3306 και 3389 και 5900.  

Σε παράδειγμα με βαθμολογία 92 στα 100 η ακρίβεια ήταν 95 και η φρεσκάδα ήταν 100 και η κάλυψη ήταν 100 και η έκθεση ήταν 55 επειδή ήταν ανοικτές οι θύρες 135 και 445 και 139. Οι τρεις ανοικτές θύρες αφαιρούν 45 βαθμούς από την έκθεση. Η βαθμολογία είναι δείκτης διαφάνειας για να φαίνεται πώς προκύπτει η εικόνα και δεν αποτελεί εγγύηση ούτε βαθμολογία προγράμματος προστασίας από ιούς.  

### Τι δείχνουν οι αριθμοί στο πρόγραμμα  

Το πρόγραμμα δείχνει τους αποκλεισμούς της ημέρας και πόσες διαφορετικές διευθύνσεις IP αποκλείστηκαν και τους πρόσφατους αποκλεισμούς με ώρα και κατεύθυνση και διεύθυνση IP και θύρα και λίστα. Δείχνει επίσης πόσα στοιχεία έχει κάθε λίστα και πόσο πρόσφατα ενημερώθηκε και τα επιμέρους στοιχεία της βαθμολογίας. Αυτά είναι στοιχεία δραστηριότητας από το αρχείο καταγραφής του Windows Firewall και δεν αποδεικνύουν ότι αποτράπηκε κάποια ζημιά. Το ότι αποκλείονται πολλές διευθύνσεις δεν αποδεικνύει από μόνο του τίποτα. Αποτελεσματικότητα εδώ σημαίνει μόνο ότι οι συνδέσεις προς και από καταγεγραμμένα γνωστά κακόβουλα εύρη δεν ολοκληρώνονται ποτέ και ότι οι ιστότοποι του ελληνικού καταλόγου δεν ανοίγουν. Δεν υπάρχει ανεξάρτητη δοκιμή αποτελεσματικότητας ούτε τεκμηριωμένος ισχυρισμός για ποσοστό προστασίας. Λανθασμένοι αποκλεισμοί είναι πιθανοί ιδίως με τη λίστα Emerging Threats.  

### Όρια της προστασίας  

Το IpGuard δεν υπόσχεται προστασία από απειλές μέσω Tor ή άλλων δικτύων ανωνυμίας. Η αναφορά στο PeerGuardian αφορά μόνο την ιδέα του τοπικού αποκλεισμού με λίστες. Οι κόμβοι εξόδου και οι ενδιάμεσοι κόμβοι του Tor αλλάζουν συνεχώς και δεν βρίσκονται σε αυτές τις λίστες εκτός αν τους έχουν καταγράψει οι πάροχοι των λιστών. Το IpGuard αποκλείει μόνο τις καταγεγραμμένες διευθύνσεις και τους τομείς του ελληνικού καταλόγου και δεν υπόσχεται τίποτα πέρα από αυτό.  

## Οι λίστες αποκλεισμού, με απλά λόγια

Δεν είναι όλες οι λίστες αποκλεισμού το ίδιο πράγμα. Άλλες περιέχουν εύρη διευθύνσεων χωρίς καμία νόμιμη χρήση και άλλες μεμονωμένους υπολογιστές που έχουν παραβιαστεί ή έχουν απλώς αναφερθεί για κάποιο περιστατικό. Για κάθε λίστα το IpGuard ενεργεί ανάλογα με το πόσο αξιόπιστη θεωρεί την καταγραφή.

- **Spamhaus DROP / DROPv6** — εύρη διευθύνσεων που έχουν «καταληφθεί» ή χρησιμοποιούνται εξ ολοκλήρου από εγκληματικές επιχειρήσεις: δίκτυα που έχουν αφαιρεθεί από τον νόμιμο κάτοχό τους ή έχουν στηθεί για να φιλοξενούν κακόβουλο λογισμικό, υποδομές διοίκησης και ελέγχου και απάτη. Εκεί δεν υπάρχει τίποτα νόμιμο, γι' αυτό το IpGuard κόβει κάθε σύνδεση προς και από αυτά τα εύρη τόσο εισερχόμενη όσο και εξερχόμενη. Το DROPv6 είναι η αντίστοιχη λίστα για διευθύνσεις IPv6.
- **DShield πιο ενεργοί επιτιθέμενοι (SANS)** — διευθύνσεις που παρατηρήθηκαν πρόσφατα να σαρώνουν ή να επιτίθενται σε πολλά συστήματα, όπως αναφέρονται από το δίκτυο αισθητήρων του SANS Internet Storm Center. Πρόκειται για ενεργούς επιτιθέμενους και το IpGuard κόβει τις συνδέσεις προς και από τις διευθύνσεις τους τόσο εισερχόμενες όσο και εξερχόμενες.
- **Emerging Threats παραβιασμένοι υπολογιστές (Proofpoint)** — μεμονωμένοι υπολογιστές που έχουν παραβιαστεί και χρησιμοποιούνται για επιθέσεις. Το IpGuard κόβει τις συνδέσεις προς και από τις διευθύνσεις τους τόσο εισερχόμενες όσο και εξερχόμενες.
- **Ελληνικός εθνικός κατάλογος κακόβουλων ιστοτόπων** — ο επίσημος κατάλογος που τηρείται βάσει του άρθρου 4Α του ν. 5086/2024 και περιέχει ιστοτόπους που έχουν κριθεί παράνομοι όπως ιστοτόπους τυχερών παιχνιδιών χωρίς άδεια και ιστοτόπους απάτης. Οι τομείς του γράφονται στο αρχείο hosts των Windows μαζί με την παραλλαγή www και με εξαίρεση τους τομείς .gov.gr ώστε οι καταγεγραμμένοι κακόβουλοι ή παραπλανητικοί ιστότοποι να μην ανοίγουν καθόλου. Δεν γίνεται αποκλεισμός με βάση τη διεύθυνση IP επειδή μια καταγραφή μπορεί να βρίσκεται στην ίδια διεύθυνση με νόμιμους ιστοτόπους σε κοινόχρηστη φιλοξενία και ο αποκλεισμός ανά τομέα τους αφήνει ανέπαφους.

### Γιατί διαφέρει ο τρόπος αποκλεισμού

Ο αποκλεισμός με βάση τη διεύθυνση IP είναι απόλυτος καθώς ό,τι βρίσκεται σε αυτή τη διεύθυνση γίνεται απρόσιτο. Έχει νόημα μόνο όταν είναι σχεδόν βέβαιο ότι η καταγραφή αφορά κακόβουλη χρήση και όταν κανένας νόμιμος ιστότοπος δεν χρησιμοποιεί την ίδια διεύθυνση. Για τον ελληνικό κατάλογο, ο αποκλεισμός ανά τομέα μέσω του αρχείου hosts αφορά μόνο τους καταγεγραμμένους ιστοτόπους χωρίς να επηρεάζει οτιδήποτε άλλο χρησιμοποιεί τις ίδιες διευθύνσεις.

## Κατηγορίες PeerGuardian και Bluetack

Η εφαρμογή υποστηρίζει κατηγορίες λιστών PeerGuardian και Bluetack. Κάθε κατηγορία έχει δικό της διακόπτη στην εφαρμογή. Η επιλογή αποθηκεύεται στις ρυθμίσεις.

Ενεργές από προεπιλογή:

- Bogon
- Hijacked
- Spyware

Ανενεργές από προεπιλογή:

- Διαφημίσεις και ιχνηλάτες
- Level1
- Level2
- Εκπαίδευση
- Microsoft
- Proxy
- Spiders

Σημειώσεις:

- Οι επικαλυπτόμενες περιοχές από όλες τις ενεργές λίστες συγχωνεύονται σε μία ενιαία ένωση.
- Οι διπλές περιοχές αφαιρούνται.
- Ο έλεγχος μιας διεύθυνσης IP δείχνει όλες τις ενεργές κατηγορίες στις οποίες ανήκει.
- Οι λίστες προέρχονται από την Bluetack μέσω του I-Blocklist.
- Οι λίστες κατεβαίνουν από την πηγή κατά τη λειτουργία της εφαρμογής.
- Οι λίστες δεν περιλαμβάνονται στο πρόγραμμα εγκατάστασης.
- Η χρήση τους υπόκειται στους όρους χρήσης του I-Blocklist.
- Δεν βρέθηκαν ξεχωριστές λίστες Bluetack για κυβερνητικές διευθύνσεις και διευθύνσεις εταιρειών στον κατάλογο του I-Blocklist.
- Οι διευθύνσεις αυτές καλύπτονται εν μέρει από τις λίστες Level1 και Level2.
- Για τον λόγο αυτό δεν προστέθηκαν ξεχωριστές κατηγορίες για κυβερνητικές διευθύνσεις και διευθύνσεις εταιρειών.

## Εγκατάσταση
Η προεπιλεγμένη θέση εγκατάστασης είναι το `C:\Program Files\IpGuard`.

- Στο μενού Έναρξη δημιουργείται η ομάδα προγραμμάτων **IpGuard**.
- Η ομάδα περιέχει συντόμευση για την εφαρμογή IpGuard.
- Η ομάδα περιέχει συντόμευση για την απεγκατάσταση του IpGuard.
- Δημιουργείται επίσης συντόμευση στην επιφάνεια εργασίας.

### Υπηρεσία, διαχειριστής και έλεγχος IP

- Η υπηρεσία Windows **IpGuard** εγκαθίσταται μαζί με το πρόγραμμα, ξεκινά αμέσως μετά την εγκατάσταση και έχει τύπο εκκίνησης **Αυτόματη**, ώστε να ξεκινά μόνη της σε κάθε εκκίνηση των Windows. Δεν χρειάζεται να την ξεκινάς χειροκίνητα.
- Άνοιξε τον client από **Έναρξη → IpGuard → IpGuard** ως κανονικός χρήστης. Η προβολή κατάστασης και ο **Έλεγχος IP** δεν χρειάζονται δικαιώματα διαχειριστή.
- Δικαιώματα διαχειριστή χρειάζονται μόνο για αλλαγές: λειτουργία Block/Monitor, παύση/συνέχιση, ανανέωση λιστών, ενεργοποίηση/απενεργοποίηση κατηγοριών και προσθήκη στη λίστα επιτρεπόμενων. Για αυτές, κλείσε τον client και άνοιξέ τον με δεξί κλικ → **Εκτέλεση ως διαχειριστής**.
- Δοκιμή ελέγχου IP: γράψε `1.10.16.1` στο πεδίο ελέγχου και πάτησε **Έλεγχος IP**. Το αποτέλεσμα εμφανίζεται κάτω από το πεδίο και δείχνει αν η IP είναι καθαρή, καταχωρισμένη σε λίστα ή στη λίστα επιτρεπόμενων, μαζί με τις κατηγορίες που ταιριάζουν.

### Αν η υπηρεσία δεν απαντά

1. Περίμενε λίγα δευτερόλεπτα μετά την εγκατάσταση ή την εκκίνηση των Windows και δοκίμασε ξανά τον έλεγχο IP· δεν χρειάζεται διαχειριστής για αυτό.
2. Πάτησε **Win+R**, γράψε `services.msc` και πάτησε Enter. Βρες την υπηρεσία **IpGuard**: πρέπει να είναι **Σε εκτέλεση** και **Αυτόματη**. Αν είναι σταματημένη, ξεκίνα την (αυτό το βήμα μπορεί να ζητήσει διαχειριστή).
3. Κλείσε και ξανάνοιξε τον client από το μενού Έναρξη και δοκίμασε ξανά `1.10.16.1`.
4. Αν συνεχίζει, σημείωσε τον κωδικό στην παρένθεση στο μήνυμα σφάλματος (π.χ. `no_reply`, `timeout`, `service_error`) και κάνε επανεκκίνηση ή επανεγκατάσταση της τελευταίας έκδοσης MSI.


Κατεβάστε το πρόγραμμα εγκατάστασης από τη σελίδα των [εκδόσεων](../../releases) και εκτελέστε το. Θα σας ζητηθούν δικαιώματα διαχειριστή καθώς το IpGuard εγκαθιστά μια υπηρεσία των Windows και κανόνες τείχους προστασίας. Κατά την απεγκατάσταση, η υπηρεσία και όλοι οι κανόνες του IpGuard αφαιρούνται.

## Χτίσιμο από τον πηγαίο κώδικα

Χρειάζονται το .NET 8 SDK και το WiX 5.0.2 (`dotnet tool install --global wix --version 5.0.2`). Το WiX v6 και οι νεότερες εκδόσεις απαιτούν αποδοχή της EULA του Open Source Maintenance Fee.

```powershell
dotnet build -c Release
dotnet publish src/IpGuard.Service -c Release -r win-x64 --self-contained false
./installer/build.ps1 -Version 1.0.0
```

## Πώς λειτουργεί

- Η υπηρεσία κατεβάζει κάθε λίστα σύμφωνα με το δικό της πρόγραμμα και κρατά το τελευταίο αντίγραφο που δούλεψε ώστε ένα πρόβλημα στο δίκτυο να μην αφήνει τον υπολογιστή χωρίς προστασία.
- Τα εύρη ενώνονται και συμπτύσσονται ώστε να χωρούν σε κανόνες του Windows Firewall με όνομα που αρχίζει από `IpGuard-`. Το IpGuard αλλάζει μόνο τους δικούς του κανόνες με όνομα IpGuard και αφήνει όλους τους άλλους κανόνες του Windows Firewall όπως είναι.
- Οι τομείς του ελληνικού καταλόγου γράφονται σε ειδικά σημειωμένη ενότητα (`# BEGIN IpGuard Greek catalogue`) στο αρχείο hosts των Windows και αφαιρούνται όταν η υπηρεσία σταματά ή απεγκαθίσταται.
- Από την καταγραφή των συνδέσεων που απορρίπτει το τείχος προστασίας σχηματίζεται το ιστορικό πρόσφατων αποκλεισμών που δείχνει το πρόγραμμα.
- Η βαθμολογία προστασίας δείχνει ποιες λίστες είναι ενεργές και πόσο πρόσφατα ενημερώθηκαν.

## Απόρρητο

Το IpGuard δεν στέλνει δεδομένα σε κανέναν. Συνδέεται προς τα έξω μόνο για να κατεβάσει τις λίστες αποκλεισμού. Το ιστορικό αποκλεισμών παραμένει στον τοπικό υπολογιστή.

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

<br>![IpGuard client](docs/screenshot.png)

## What IpGuard is and is not

IpGuard is **not an antivirus**: it does not scan files, remove malware, or
detect viruses. It is **not a replacement firewall** either: Windows Firewall
still does the packet filtering; IpGuard feeds it blocklist rules, and blocks
Greek catalogue domains through the hosts file.

It is a local IP blocklist guard, PeerGuardian-style for modern Windows: it
fills the gap that Windows Firewall and Defender do not block known-bad
internet ranges by reputation, especially outbound connections to
command-and-control or cybercrime infrastructure. It protects against
malicious connections inbound (scans, attacks from listed ranges) and
outbound (malware or unwanted software contacting listed ranges).

It does not protect against email spam (Spamhaus is known for anti-spam
lists, but DROP is about hijacked netblocks, not inbox filtering), does not
provide general phishing-site protection (only Greek national catalogue
domains are blocked, via the hosts file), does not inspect traffic content,
and does not replace updates, antivirus, or a router firewall.

## What it blocks

| Feed | Tier | Direction |
|---|---|---|
| Spamhaus DROP / DROPv6 | Block | Inbound + Outbound |
| DShield top attackers (SANS) | Block | Inbound + Outbound |
| Emerging Threats compromised hosts (Proofpoint) | Block | Inbound + Outbound |
| Greek national catalogue of malicious websites | Block | Domains via hosts file |

All feeds block. IP feeds are blocked with Windows Firewall rules; Greek
catalogue domains are blocked through a marked section in the Windows hosts
file, so legitimate sites sharing the same address on shared hosting are not
blocked along with them.

## What protection it gives in practice  



In a verified run on 31 December 2026 Spamhaus DROP had 1,766 ranges and DROPv6 had 91 ranges while DShield had 20 addresses and Emerging Threats had 1,859 addresses. In total about 3,736 listed ranges and addresses were blocked for both inbound and outbound connections. Separately the Greek catalogue domains were blocked through the hosts file so the corresponding websites do not open.  

The protection is about connections to and from known bad infrastructure. It blocks inbound scans and attacks from listed addresses and blocks outbound connections when malware tries to talk to command-and-control infrastructure. In monitor mode nothing is blocked until blocking is enabled. IpGuard does not check files and does not stop viruses or email spam and does not protect against a phishing page that has already opened.  

### How the rating is calculated  

The rating from 0 to 100 is a weighted average with accuracy at 35% and freshness at 25% and coverage at 25% and exposure at 15%. Accuracy is the average precision of the blocking lists. Freshness falls when a list is older than its refresh interval. Coverage rises with more loaded lists and with IPv6 coverage and with blocking enabled while monitor mode loses points. Exposure falls by 15 points for each open risky listening port among 21 and 23 and 135 and 139 and 445 and 1433 and 3306 and 3389 and 5900.  

In an example rating of 92 out of 100 accuracy was 95 and freshness was 100 and coverage was 100 and exposure was 55 because ports 135 and 445 and 139 were open. The three open ports take 45 points off exposure. The rating is a transparency indicator showing how the picture is formed and it is not a guarantee and not an antivirus score.  

### What the numbers in the client show  

The client shows blocks today and how many unique IP addresses were blocked and recent blocks with time and direction and IP address and port and list. It also shows feed counts and freshness and the rating components. These are activity metrics from the Windows Firewall log and they are not proof of prevented damage. Blocking many addresses alone proves nothing. Effectiveness here means only that connections to and from listed known-bad ranges never complete and that Greek catalogue sites do not open. No independent efficacy test and no percentage protection claim exists. False positives are possible especially with Emerging Threats.  

### Limits of the protection  

IpGuard does not promise protection against Tor or anonymous-network threats. The PeerGuardian comparison is only about the local blocklist concept. Tor exit nodes and relays change constantly and are not in these lists unless listed by the providers. IpGuard blocks only listed addresses and Greek catalogue domains and promises nothing beyond that.  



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
  gambling, fraud and the like). Its domains are blocked through the Windows
  hosts file (including the www variant, excluding .gov.gr domains) rather
  than by IP: a listing may share an address with legitimate sites on shared
  hosting, and blocking by domain avoids breaking them.

### Why the blocking methods differ

IP blocking is a blunt action: everything at the address becomes unreachable.
It is worth it only when the listing is almost certainly malicious and nothing
legitimate shares the address. For the Greek catalogue, blocking by domain
through the hosts file targets exactly the listed websites without touching
anything else that shares their addresses.

## PeerGuardian and Bluetack categories

IpGuard supports PeerGuardian and Bluetack list categories. Each category has its own toggle in the client. The choice is stored in the configuration.

Enabled by default:

- Bogon
- Hijacked
- Spyware

Disabled by default:

- Ads and trackers
- Level1
- Level2
- Education
- Microsoft
- Proxy
- Spiders

Notes:

- Overlapping ranges from every enabled list are merged into one union.
- Duplicate ranges are removed.
- Checking an IP address shows every enabled category it belongs to.
- The lists come from Bluetack through I-Blocklist.
- The lists are downloaded from the source while the app runs.
- The lists are not bundled with the installer.
- Their use is subject to the I-Blocklist terms of service.
- No separate Bluetack lists for government addresses and corporate addresses were found in the I-Blocklist catalogue.
- Those addresses are partly covered by the Level1 and Level2 lists.
- Separate government and corporate categories were therefore not added.

## Install
The default installation location is `C:\Program Files\IpGuard`.

- The installer creates an **IpGuard** program group in the Start Menu.
- The group contains a shortcut to the IpGuard client.
- The group contains an uninstall shortcut.
- A desktop shortcut is also created.

### Service, administrator rights, and checking an IP

- The **IpGuard** Windows service is installed with the program, starts immediately after installation, and is set to **Automatic** startup, so it starts by itself at every Windows boot. You do not need to start it manually.
- Open the client from **Start → IpGuard → IpGuard** as a normal user. Viewing status and using **Check IP** do not require administrator rights.
- Administrator rights are needed only for changes: Block/Monitor mode, pause/resume, refreshing lists, enabling/disabling categories, and adding to the allowlist. For those, close the client and reopen it with right-click → **Run as administrator**.
- Check-IP test: type `1.10.16.1` in the check field and click **Check IP**. The result appears below the field and shows whether the IP is clean, listed, or allowlisted, together with any matching categories.

### If the service is not responding

1. Wait a few seconds after installation or Windows startup and try Check IP again; administrator rights are not needed for this.
2. Press **Win+R**, type `services.msc`, and press Enter. Find the **IpGuard** service: it should be **Running** and **Automatic**. If it is stopped, start it (this step may ask for administrator rights).
3. Close and reopen the client from the Start Menu and test `1.10.16.1` again.
4. If it still fails, note the code in parentheses in the error message (for example `no_reply`, `timeout`, or `service_error`), then restart Windows or reinstall the latest MSI.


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
- Greek catalogue domains are written to a marked section
  (`# BEGIN IpGuard Greek catalogue`) in the Windows hosts file and removed
  when the service stops or is uninstalled.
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
## Author / Δημιουργός

Nikiforos Kontopoulos, Kontopoulos Consulting, https://kontopoulos.tech
