# Runestone 🎲

**Έκδοση Fair** · Για δημόσια επαληθεύσιμες ζαριές διάβασε πρώτα το [FAIR.md](FAIR.md). Μετά τη σύνδεση του bot στείλε κανονικό μήνυμα με πραγματικό mention, π.χ. `@Runestone fair d20+5 adv`. Κάθε παίκτης μπορεί να ανοίξει το [FairCheck.html](FairCheck.html) τοπικά, χωρίς να τρέξει το bot. Το `/roll` παραμένει για τοπικές ζαριές. Οι παρακάτω οδηγίες για την τυχαιότητα και το RANDOM.ORG αφορούν μόνο το `/roll`.

Bot για ένα Discord server, σε C# και .NET 10. Λειτουργεί μέσω Discord Gateway με εξερχόμενη σύνδεση WebSocket. Το εκτελέσιμο για Windows x64 χρειάζεται το [.NET 10 Runtime](https://dotnet.microsoft.com/download/dotnet/10.0). Αν αναπτύσσεις ήδη σε .NET 10 στο ίδιο PC, είσαι έτοιμος.

## Δοκιμή σε PowerShell χωρίς Discord

Αποσυμπίεσε το ZIP, άνοιξε PowerShell στον φάκελο με το εκτελέσιμο και τρέξε όποιο παράδειγμα θέλεις.

```powershell
.\Runestone.exe --local "d20 + 5 + d4" adv
.\Runestone.exe --local "4d6kh3"
.\Runestone.exe --sample 1000000
```

Οι δύο πρώτες εντολές ρίχνουν ζάρια. Η τρίτη μετρά τις εμφανίσεις κάθε έδρας σε ένα εκατομμύριο d20. Όλες δουλεύουν offline με την κρυπτογραφική γεννήτρια του λειτουργικού. Το δείγμα αλλάζει σε κάθε εκτέλεση.

## Σύνδεση με το Discord

1. Στο [Discord Developer Portal](https://discord.com/developers/applications) επίλεξε **New Application**. Χρησιμοποίησε ξεχωριστή εφαρμογή για το bot. Άφησε κενό το **Interactions Endpoint URL** και απενεργοποιημένα τα privileged intents.
2. Στο **Installation** ενεργοποίησε **Guild Install** και **Discord Provided Link**. Στα **Default Install Settings → Guild Install** διάλεξε τα scopes `bot` και `applications.commands`. Επίλεξε **View Channels**, **Send Messages** και **Embed Links** για τα κανάλια του παιχνιδιού. Δεν χρειάζεται Administrator. Αποθήκευσε και άνοιξε το Install Link για να προσθέσεις το bot στον server.
3. Στο Discord ενεργοποίησε **User Settings → Advanced → Developer Mode**. Κάνε δεξί κλικ στο εικονίδιο του server και επίλεξε **Copy Server ID**.
4. Άνοιξε το εκτελέσιμο και επικόλλησε το Server ID. Στη σελίδα **Bot** της νέας εφαρμογής πάρε το bot token από το **Reset Token**. Κάθε reset ακυρώνει το προηγούμενο token. Επικόλλησε το νέο token μόνο στην κρυφή προτροπή του προγράμματος και πάτησε Enter. Δεν θα εμφανιστούν χαρακτήρες. Μην το στείλεις σε chat.
5. Όταν εμφανιστεί **Online**, γράψε `/roll` στο Discord, επίλεξε το πεδίο `dice` και δώσε `d20+5`. Οι παίκτες χρειάζονται το δικαίωμα **Use Application Commands**. Το bot καταχωρίζει ή ενημερώνει μόνο την εντολή `/roll` της συγκεκριμένης εφαρμογής στον συγκεκριμένο server.
6. Άφησε το πρόγραμμα ανοιχτό όσο παίζετε. Το **Ctrl+C** το σταματά. Για συνεχή διαθεσιμότητα χρειάζεται υπολογιστή που παραμένει online. Τρέξε ένα instance ανά token.

## Στο τραπέζι

| Παράδειγμα | Τι κάνει |
| --- | --- |
| `/roll dice:d20+5 label:Ray of Frost` | Attack roll με ενδεικτικό bonus +5 |
| `/roll dice:1d8 label:Cold damage` | Ζημιά, αν πετύχει η επίθεση |
| `/roll dice:d20+5+d4 mode:Advantage` | Κρατά το μεγαλύτερο d20, προσθέτει μία φορά το 5 και μία το d4 |
| `/roll dice:d20-1 mode:Disadvantage` | Κρατά το μικρότερο d20 και αφαιρεί 1 |
| `/roll dice:4d6kh3` | Κρατά τα τρία μεγαλύτερα d6 |
| `/roll dice:2d20kl1+4` | Κρατά το μικρότερο d20 και προσθέτει 4 |
| `/roll dice:8d6` | Αθροίζει οκτώ d6 και δείχνει όλα τα αποτελέσματα |
| `/roll dice:d20+3 secret:True` | Το αποτέλεσμα εμφανίζεται μόνο στον παίκτη που έδωσε την εντολή |

Στο Discord, το mode και το secret επιλέγονται από τις επιλογές της εντολής. Για κανονική ζαριά παράλειψε το mode. Τα απορριφθέντα ζάρια εμφανίζονται διαγραμμένα. Η ένδειξη Natural 1 ή Natural 20 αφορά το d20 που κρατήθηκε στην πρώτη ομάδα, πριν από τα bonus. Ο DM κρίνει την επιτυχία.

Όρια ανά εντολή · 1 έως 100 ζάρια συνολικά, 2 έως 1.000 έδρες, έως 12 όροι, έως 100 χαρακτήρες, σταθερές έως 9.999. Το επιπλέον d20 του advantage προσμετράται. Για advantage ή disadvantage ξεκίνα με ένα d20 χωρίς kh/kl και μην προσθέσεις άλλο d20.

## Πηγές τυχαιότητας

**Κανονική λειτουργία** · Κάθε ζάρι χρησιμοποιεί `RandomNumberGenerator.GetInt32(1, sides + 1)`. Η .NET απορρίπτει τις πλεονάζουσες τιμές για να αποφύγει το modulo bias. Δεν χρειάζεται εξωτερική υπηρεσία τυχαιότητας ή χειροκίνητο seed.

**Υβριδική λειτουργία** · Για να συνδυάσεις και ατμοσφαιρικό θόρυβο, απόκτησε [API key στο RANDOM.ORG](https://api.random.org/) και ξεκίνησε με την παρακάτω εντολή. Έλεγξε το quota και τους όρους του λογαριασμού σου πριν τη χρήση.

```powershell
.\Runestone.exe --hybrid
```

Θα ζητήσει και το δεύτερο κλειδί σε κρυφή προτροπή. Περίμενε την ένδειξη **RANDOM.ORG batch ready**. Το bot αντλεί παρτίδες των 4.096 bits στο παρασκήνιο και χρησιμοποιεί κάθε δείγμα των 16 bits μία φορά. Το αίτημα περιέχει το API key της υπηρεσίας, το μέγεθος και τις παραμέτρους της παρτίδας. Δεν περιλαμβάνει στοιχεία των παικτών, εντολές ή Discord token.

Για κάθε υποψήφια τιμή συνδυάζει το δείγμα με 16 νέα bits από τη γεννήτρια του λειτουργικού μέσω XOR. Έπειτα απορρίπτει το τμήμα του εύρους που δεν μοιράζεται ισόποσα. Για d20 κρατά τις τιμές 0–65.519 και απορρίπτει τις 65.520–65.535. Έτσι αντιστοιχούν ακριβώς 3.276 αποδεκτές τιμές σε κάθε έδρα. Στην απόρριψη γίνεται νέα δειγματοληψία.

Αν η μνήμη δειγμάτων αδειάσει ή η υπηρεσία δεν απαντά, το bot συνεχίζει με την τοπική κρυπτογραφική γεννήτρια. Η ένδειξη κάτω από κάθε αποτέλεσμα δείχνει την πηγή. Σε μερική κάλυψη αναφέρει πόσα από τα ζάρια χρησιμοποίησαν και τη δεύτερη πηγή. Αποτυχία της τοπικής γεννήτριας ακυρώνει τη ζαριά. Η λειτουργία αυτή προϋποθέτει εμπιστοσύνη στον υπολογιστή και τον διαχειριστή του bot. Δεν παρέχει δημόσια επαληθεύσιμη απόδειξη της ρίψης.

## Για ανάπτυξη

Άνοιξε το `Runestone.slnx` σε Visual Studio με .NET 10 SDK ή τρέξε από τον φάκελο της λύσης τις παρακάτω εντολές. Το bot χρησιμοποιεί μόνο βιβλιοθήκες της .NET. Τα tests χρειάζονται τα πακέτα xUnit από το NuGet.

```powershell
dotnet test Runestone.slnx -c Release
dotnet run --project Runestone -- --local "d20+4" dis
dotnet run --project Runestone
dotnet publish Runestone -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Για εκτέλεση χωρίς πληκτρολόγηση ρύθμισε στο περιβάλλον της διεργασίας τα `DISCORD_GUILD_ID` και `DISCORD_BOT_TOKEN` μέσω του διαχειριστή μυστικών του host. Το `RANDOM_ORG_API_KEY` διαβάζεται μόνο με `--hybrid`. Το πρόγραμμα δεν αποθηκεύει τα κλειδιά σε αρχείο.

Τα tests προσομοιώνουν το Discord Gateway, το REST API και το RANDOM.ORG. Για live έλεγχο στον server, δοκίμασε μία δημόσια ρίψη και μία με secret. Αν δεν εμφανίζεται η εντολή, έλεγξε ότι αντέγραψες το ID του server, ότι έχει ολοκληρωθεί το Guild Install και ότι η κονσόλα γράφει Online.

[.NET GetInt32](https://learn.microsoft.com/dotnet/api/system.security.cryptography.randomnumbergenerator.getint32) · [Discord Gateway](https://docs.discord.com/developers/events/gateway) · [Discord setup](https://docs.discord.com/developers/quick-start/getting-started) · [RANDOM.ORG API](https://api.random.org/json-rpc/4/basic)
