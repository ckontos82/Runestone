# Runestone 🎲

Το Runestone είναι ένα bot για ζαριές D&D σε έναν Discord server, γραμμένο σε C# με .NET 10. Με το `/roll` παίρνεις αμέσως αποτέλεσμα. Με το `fair` κάθε παίκτης μπορεί να υπολογίσει ξανά την ίδια ζαριά από το αρχικό μήνυμα.

| Θέλω να… | Τι γράφω στο Discord |
| --- | --- |
| Κάνω ένα ability check με +5 | `/roll dice:d20+5` |
| Ρίξω με advantage και ένα επιπλέον d4 | `/roll dice:d20+5+d4 mode:Advantage` |
| Δω μόνο εγώ το αποτέλεσμα | `/roll dice:d20+3 secret:True` |
| Δώσω σε όλους τη δυνατότητα να ελέγξουν τη ζαριά | `@Runestone fair d20+5 adv` |

Για το `fair`, επίλεξε το bot από τη λίστα των mentions στο Discord. Αν το δικό σου bot έχει άλλο όνομα, χρησιμοποίησε εκείνο.

## Γρήγορη εκκίνηση σε Windows x64

Η έκδοση **self-contained** περιλαμβάνει το .NET Runtime. Αποσυμπίεσε το ZIP και κράτησε τα `Runestone.exe` και `appsettings.json` στον ίδιο φάκελο. Αν στήνεις το bot για πρώτη φορά, ακολούθησε πρώτα τα [βήματα σύνδεσης στο Discord](#discord-setup).

1. Άνοιξε το `appsettings.json` σε έναν επεξεργαστή κειμένου και συμπλήρωσε τα δύο πρώτα πεδία. Κράτησε τα εισαγωγικά γύρω από το ID.
2. Αποθήκευσε το αρχείο και κάνε διπλό κλικ στο `Runestone.exe`.
3. Όταν εμφανιστεί η ένδειξη **Online**, δοκίμασε `/roll dice:d20+5` σε κανάλι του server. Άφησε το παράθυρο ανοιχτό όσο παίζετε. Με `Ctrl+C` σταματάς το bot.

```json
{
  "ServerId": "1234567890123456789",
  "BotToken": "YOUR_DISCORD_BOT_TOKEN",
  "RandomOrgApiKey": ""
}
```

| Πεδίο | Τιμή | Πότε χρειάζεται |
| --- | --- | --- |
| `ServerId` | Το **Copy Server ID** του server όπου εγκατέστησες το bot | Για σύνδεση στο Discord |
| `BotToken` | Το token από την καρτέλα **Bot** του Discord Developer Portal | Για σύνδεση στο Discord |
| `RandomOrgApiKey` | Το [API key του RANDOM.ORG](https://api.random.org/) | Μόνο με `--hybrid` |

Το Runestone διαβάζει το αρχείο δίπλα στο εκτελέσιμο κατά την εκκίνηση, ακόμη και αν το ανοίξεις από συντόμευση ή άλλο φάκελο. Μετά από αλλαγές κάνε επανεκκίνηση. Αν αναβαθμίζεις από προηγούμενη έκδοση, μετέφερε τις τιμές από τις μεταβλητές περιβάλλοντος στο JSON. Η νέα έκδοση δεν ζητά στοιχεία από την κονσόλα.

> [!WARNING]
> Το `appsettings.json` περιέχει τα κλειδιά σε απλό κείμενο. Το Git το αγνοεί, αλλά το build και το publish το αντιγράφουν στον φάκελο εξόδου. Πριν μοιραστείς ZIP, βάλε στο αντίγραφο που θα στείλεις το [κενό πρότυπο](Runestone/appsettings.example.json) με όνομα `appsettings.json`. Κράτησε το προσωπικό σου αρχείο στο μηχάνημα που τρέχει το bot.

<a id="discord-setup"></a>

## Πρώτη σύνδεση στο Discord

1. Στο [Discord Developer Portal](https://discord.com/developers/applications) επίλεξε **New Application** ή άνοιξε την υπάρχουσα εφαρμογή του bot. Θα χρειαστείς το token από την καρτέλα **Bot**. Αν έχεις ήδη έγκυρο token, μπορείς να το χρησιμοποιήσεις ξανά.
2. Άφησε κενό το **Interactions Endpoint URL**. Το Runestone συνδέεται στο Discord Gateway μέσω WebSocket. Τα privileged intents μπορούν να παραμείνουν απενεργοποιημένα.
3. Στο **Installation** ενεργοποίησε **Guild Install** και **Discord Provided Link**. Στα **Default Install Settings → Guild Install** επίλεξε τα scopes `bot` και `applications.commands`.
4. Δώσε στο bot **View Channel**, **Send Messages** και **Embed Links** στο κανάλι του παιχνιδιού. Για threads πρόσθεσε **Send Messages in Threads**. Οι παίκτες χρειάζονται **Use Application Commands** για το `/roll`.
5. Αποθήκευσε τις ρυθμίσεις και άνοιξε το **Install Link** για να προσθέσεις το bot στον server. Στο Discord ενεργοποίησε **User Settings → Advanced → Developer Mode**. Κάνε δεξί κλικ στο εικονίδιο του server και επίλεξε **Copy Server ID**.

Τρέξε ένα instance ανά token. Κατά τη σύνδεση το bot καταχωρίζει ή ενημερώνει το `/roll` στον server που όρισες στο `ServerId`.

## Ζαριές με /roll

Συμπλήρωσε το πεδίο `dice` και, αν θέλεις, διάλεξε `mode`, πρόσθεσε περιγραφή με `label` ή χρησιμοποίησε το `secret`. Χωρίς το `secret` η ζαριά εμφανίζεται στο κανάλι.

| Παράδειγμα | Αποτέλεσμα |
| --- | --- |
| `/roll dice:d20+5 label:Ray of Frost` | Ρίψη επίθεσης με bonus +5 |
| `/roll dice:1d8 label:Cold damage` | Ζημιά αν πετύχει η επίθεση |
| `/roll dice:d20-1 mode:Disadvantage` | Κρατά το μικρότερο από δύο d20 και αφαιρεί 1 |
| `/roll dice:4d6kh3` | Κρατά τα τρία μεγαλύτερα d6 και τα αθροίζει |
| `/roll dice:2d20kl1+4` | Κρατά το μικρότερο d20 και προσθέτει 4 |
| `/roll dice:8d6` | Δείχνει τις οκτώ τιμές και το άθροισμα |

Το `kh` σημαίνει *keep highest* και το `kl` *keep lowest*. Τα ζάρια που απορρίπτονται εμφανίζονται διαγραμμένα. Η ένδειξη **Natural 1** ή **Natural 20** αφορά την τιμή του d20 που κρατήθηκε στην πρώτη ομάδα, πριν από τα bonus.

Για advantage ή disadvantage ξεκίνα με ένα `d20` χωρίς `kh` ή `kl` και μην προσθέσεις άλλο d20. Στο `d20+5+d4` με advantage το bot ρίχνει δύο d20, κρατά το μεγαλύτερο και προσθέτει μία φορά το 5 και μία φορά το d4.

Κάθε έκφραση δέχεται έως 100 χαρακτήρες, 12 όρους και 100 ζάρια συνολικά, μαζί με το επιπλέον d20 του advantage ή disadvantage. Κάθε ζάρι έχει 2 έως 1.000 έδρες και κάθε σταθερά φτάνει έως το 9.999.

## Δημόσιος έλεγχος με fair

1. Συμφωνήστε ποια ρίψη μετράει. Στείλε στο κανάλι ένα μήνυμα όπως `@Runestone fair d20+5 adv` και άφησέ το χωρίς επεξεργασία.
2. Το ID αυτού του μηνύματος καθορίζει έναν μελλοντικό γύρο του drand Quicknet. Λίγα δευτερόλεπτα αργότερα το bot δημοσιεύει το αποτέλεσμα, τον γύρο και τη γραμμή `RS1`.
3. Για να το ελέγξεις, κατέβασε το [FairCheck.html](FairCheck.html) και άνοιξέ το τοπικά σε browser με πρόσβαση στο διαδίκτυο. Επίλεξε **Copy Message Link** στο **αρχικό μήνυμα του παίκτη** και επικόλλησε τον σύνδεσμο και την εντολή από τη λέξη `fair` και μετά. Προαιρετικά πρόσθεσε το `RS1` από την απάντηση του bot.

Αν οι πηγές δεν απαντήσουν, ξαναδοκίμασε τον έλεγχο με το **ίδιο μήνυμα**. Νέο μήνυμα σημαίνει νέο ID και νέα ζαριά. Οι ρίψεις `fair` είναι δημόσιες και λειτουργούν χωρίς κλειδί RANDOM.ORG. Δες το [FAIR.md](FAIR.md) για τον κανόνα RS1, τα όρια του ελέγχου και την προαιρετική επαλήθευση BLS.

## Πηγές τυχαιότητας του /roll

Στην κανονική λειτουργία το bot χρησιμοποιεί τη γεννήτρια του λειτουργικού μέσω της [`RandomNumberGenerator.GetInt32(1, sides + 1)`](https://learn.microsoft.com/dotnet/api/system.security.cryptography.randomnumbergenerator.getint32). Η μέθοδος απορρίπτει τις πλεονάζουσες τιμές ώστε κάθε έδρα να έχει την ίδια πιθανότητα.

Για να προσθέσεις ατμοσφαιρικό θόρυβο από το RANDOM.ORG, συμπλήρωσε το `RandomOrgApiKey`, έλεγξε το διαθέσιμο quota και ξεκίνησε το bot από PowerShell με την εντολή

```powershell
.\Runestone.exe --hybrid
```

Όταν εμφανιστεί **RANDOM.ORG batch ready**, το bot έχει λάβει 4.096 bits. Συνδυάζει κάθε δείγμα των 16 bits με 16 νέα bits από το λειτουργικό μέσω XOR και απορρίπτει τις τιμές που δεν μοιράζονται ισόποσα στις έδρες. Για d20 κρατά τις τιμές 0–65.519 και απορρίπτει τις 65.520–65.535. Έτσι κάθε έδρα αντιστοιχεί σε 3.276 αποδεκτές τιμές.

Αν εξαντληθούν τα δείγματα ή η υπηρεσία δεν απαντά, το bot συνεχίζει με την τοπική γεννήτρια. Η ένδειξη κάτω από κάθε αποτέλεσμα δείχνει πόσα ζάρια χρησιμοποίησαν και τη δεύτερη πηγή. Και στις δύο λειτουργίες του `/roll` οι παίκτες εμπιστεύονται τον υπολογιστή που εκτελεί το bot. Για ανεξάρτητο έλεγχο χρησιμοποιήστε `fair`.

## Δοκιμή χωρίς Discord

Οι παρακάτω εντολές λειτουργούν offline, χωρίς `appsettings.json` ή κλειδιά. Η τελευταία μετρά πόσες φορές εμφανίστηκε κάθε έδρα σε ένα εκατομμύριο ρίψεις d20.

```powershell
.\Runestone.exe --local "d20 + 5 + d4" adv
.\Runestone.exe --local "4d6kh3"
.\Runestone.exe --sample 1000000
```

## Ανάπτυξη και δημοσίευση

Για build από τον πηγαίο κώδικα χρειάζεσαι το [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Άνοιξε το [Runestone.slnx](Runestone.slnx) στο Visual Studio ή τρέξε τις παρακάτω εντολές από τη ρίζα του repository.

```powershell
dotnet test Runestone.slnx -c Release
dotnet run --project Runestone -- --local "d20+4" dis
```

Για σύνδεση στο Discord από τον πηγαίο κώδικα, δημιούργησε το τοπικό αρχείο ρυθμίσεων μόνο αν λείπει.

```powershell
if (-not (Test-Path .\Runestone\appsettings.json)) {
    Copy-Item .\Runestone\appsettings.example.json .\Runestone\appsettings.json
}
```

Συμπλήρωσε το `Runestone/appsettings.json` και εκτέλεσε `dotnet run --project Runestone`. Το αρχείο που μπαίνει στο Git είναι το `Runestone/appsettings.example.json` με κενές τιμές.

### Self-contained publish για Windows x64

Χρησιμοποίησε το [FolderProfile](Runestone/Properties/PublishProfiles/FolderProfile.pubxml) του Visual Studio ή εκτέλεσε την παρακάτω εντολή από τη ρίζα του repository.

```powershell
dotnet publish Runestone -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\publish
```

Στον φάκελο `publish` θα βρεις το `Runestone.exe` και το εξωτερικό `appsettings.json`. Αν λείπει το τοπικό αρχείο από το project, το build και το publish χρησιμοποιούν το κενό πρότυπο. Για αναβάθμιση υπάρχουσας εγκατάστασης, σταμάτησε το bot, αντικατάστησε μόνο το εκτελέσιμο και κράτησε το συμπληρωμένο JSON.

## Αν κάτι δεν λειτουργεί

| Ένδειξη | Τι να ελέγξεις |
| --- | --- |
| `Configuration file not found` | Το αρχείο πρέπει να λέγεται `appsettings.json` και να βρίσκεται δίπλα στο εκτελέσιμο που άνοιξες. Έλεγξε μήπως τα Windows πρόσθεσαν κατάληξη `.txt`. |
| `Invalid JSON format` | Έλεγξε τα διπλά εισαγωγικά και τα κόμματα. Γράψε το `ServerId` ως συμβολοσειρά. |
| `Invalid ServerId` | Χρησιμοποίησε το ID του server, με ψηφία μόνο, χωρίς κενά ή αρχικά μηδενικά. |
| `Missing BotToken` ή `Check your Discord bot token` | Βεβαιώσου ότι έχεις βάλει το ενεργό bot token στο αρχείο της εγκατάστασης που τρέχεις. |
| Το bot είναι online αλλά λείπει το `/roll` | Έλεγξε το `ServerId`, το Guild Install, το scope `applications.commands` και το δικαίωμα **Use Application Commands**. |
| `RandomOrgApiKey is required for hybrid mode` | Συμπλήρωσε το κλειδί ή ξεκίνησε το πρόγραμμα χωρίς `--hybrid`. |
