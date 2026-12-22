# Accessible Android Debloater (AAD) 1.5.0

**Stáhnout poslední stabilní vydání z GitHubu**

[Česky pro Windows (ZIP)](https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/AAD-CS.zip) · [Anglicky pro Windows (ZIP)](https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/AAD-EN.zip)

Autory aplikace jsou **Matěj Plch a Codex**.

[English documentation](README.en.md) · [Česká příručka](data/navod.txt) · [English guide](data/help.en.txt)

## Jak začít s AAD 1.5.0

Pro vyzkoušení bez telefonu použijte po sestavení s testy soubor `build/cs/Demo.exe`. Ukázka má vlastní zkušební složku a model telefonu s Androidem 16. Změny na tomto modelu platí jen do ukončení. Program v `dist` naproti tomu pracuje s připojeným telefonem. Na realme 16 5G s Androidem 16 jsme v obou jazycích ověřili načtení a filtrování přes USB. Wi-Fi je experimentální a ověřili jsme ji zatím jen v simulaci. Testy rozhraní neověřují srozumitelnost hlasových hlášení NVDA.

Po Alt+N procházejte seznam šipkami. Mezerník označuje aplikace. Alt+V zpracuje jen označené. Alt+D zahrnuje i neoznačená doporučení, nikdy však rozšířený výběr ani celý telefon. Escape zruší osmivteřinové odpočítávání. Alt+Y volí pouhé vypínání, pokud lze i odebírat. Na Androidu 17 a vyšším používá tato verze nadále pouze vypínání.

Alt+A otevře přehled všech nainstalovaných balíčků hlavního uživatele. Hledejte podle názvu nebo označení a tabulátorem přejděte na filtr. F2 vysvětlí důvod. Enter v seznamu přejde na dostupnou položku v doporučeních, rozšířeném výběru nebo obnově. Předchozí zaškrtnutí se zachovají. Změny mimo AAD nemají záznam obnovy.

Alt+W otevře připojení. Pro vlastní instalaci vyberte adb.exe verze 37.0.3 pro Windows. Program ověří tři soubory podle přiložených otisků a použije vlastní kopii. U [bezdrátového ladění](https://developer.android.com/tools/adb#wireless) na Androidu 11 a vyšším porovnejte s telefonem párovací i připojovací adresu a port. AAD používá krátkodobý kód přes standardní vstup. Při chybějících údajích o identitě, portu TLS, změně spojení nebo více zařízeních se práce zastaví. Podrobnosti jsou v F1.

Aplikace pro Windows 10 a 11 s .NET Framework 4.8 a telefon s Androidem od verze 9. Spouští se přímo soubor AAD.exe pod běžným uživatelským účtem. Návod je v souboru data/navod.txt a přímo v aplikaci pod F1. Pro první ověření na skutečném telefonu použijte Alt+N, zkontrolujte nabídku a přes F2 důvod doporučení. Zkuste jednu postradatelnou položku a její obnovení před použitím celé dávky.

## Aktualizace databází

Alt+B porovná po volbě Zkontrolovat aktualizace šest datových souborů a licence ze dvou veřejných zdrojů. Týdenní kontrola při spuštění je volitelná. Samotná kontrola doporučení nezmění. AAD přes HTTPS čte pouze metadata z api.github.com a změněné soubory z raw.githubusercontent.com. Neodesílá údaje z telefonu.

Před použitím AAD ověří shodu dat s příslušnou revizí GitHubu, velikost, formát a kompatibilitu všech šesti seznamů. Nepřijme změnu licence. Přísnější pravidla mohou některá doporučení zablokovat. Nová data sama nerozšíří povolený výběr. Další položky se mohou zobrazit v přehledu aplikací. Dříve uložené změny zůstanou v Obnově, která před zásahem zopakuje bezpečnostní kontroly.

Potvrzená výměna vyžaduje nové načtení telefonu přes Alt+N. Nedotkne se probíhající práce. Sada je uložená pod aktuálním profilem AAD v podsložce databases-v1. Při spuštění se ověří SHA-256 uloženého obsahu proti záznamu chráněnému systémem Windows pro aktuálního uživatele. K dispozici je návrat k minulé sadě a vždy i k vestavěným datům. Pro obě edice stačí jedna aktualizace.

## Česká a anglická verze

Vyberte si jedno vydání podle jazyka. Obě mají stejné funkce, klávesové zkratky, bezpečnostní pravidla i formát obnovy. Každé obsahuje vlastní nápovědu, názvy aplikací, přístupné popisky pro NVDA a hlášení. Provozní údaje poskytnuté přímo systémem Windows nebo telefonem mohou zůstat v jazyce zařízení. Licence jsou v originálním znění.

AAD je zdarma. Stačí rozbalit český nebo anglický ZIP a spustit AAD.exe. Každý archiv obsahuje stručný návod, příručku pro čtení v prohlížeči a složku s licencemi a kompletním zdrojovým kódem pro oba jazyky. Program není digitálně podepsaný. Nástroje Google se stahují až se souhlasem uživatele.

## Posuzování aplikací napříč značkami

Při druhém testu na realme RMX5171 jsme v AAD 1.4.0 rozpoznali 18 cílových balíčků. Z toho 15 odebral správce balíčků pro hlavního uživatele a dva AAD vypnulo. Obchod s motivy odmítl zásah přes ADB. Podařilo se ho deaktivovat v Nastavení telefonu po ověření vlastníka. Změnu mimo AAD lze vrátit v Nastavení telefonu. Vlastní hlasový poslech není součástí tohoto měření.

- AAD rozhoduje podle vlastností aplikace a souborů napříč značkami. U APK bez systémového příznaku musí souhlasit metadata, cesta, připojení oddílu jen pro čtení a stav před prvním spuštěním. U kopií v uživatelském úložišti vyžaduje i shodu SHA-256 s rozpoznaným originálem. Při kontrole se nic neposílá na internet. Na některých zařízeních nejsou potřebné údaje čitelné.
- V rozšířeném výběru Alt+R jsou také jednotlivě prověřené záznamníky, přehrávače a některé obchody s motivy. F2 vysvětlí dopad. AAD odlišuje dotaz na rozpoznávání řeči od jeho poskytování. Chrání odečítače i syntézy bez ohledu na aktivaci. Při nejasném přístupu k oznámením změnu neprovede.
- F6 u položky seznamu otevře na podporovaných telefonech systémové informace o aplikaci. Změny na telefonu provádí vlastník sám. Stav aktualizuje Alt+N. Neaktivní tlačítko nelze použít. F4 vyhledává správu InstantWeb podle dostupné systémové aplikace.
- Devět simulovaných konfigurací ověřuje různé varianty cest a oddílů bez ohledu na značku. Fyzicky byl testován jeden telefon. Kontrola identifikátorů na konkrétním modelu nemůže potvrdit shodu na všech verzích firmwaru.

## Hry a rychlé aplikace v AAD 1.3.2

Na realme se šest známých her dodává i na oddílu `/my_preload/del-app/`. AAD ověřuje přesný název složky, APK, záznamy o původu, jediný základní APK, verzi a neporušený stav před prvním spuštěním. U těchto her znovu kontroluje verzi při odebrání pro hlavního uživatele. Android nemusí zachovat systémovou kopii pro obnovu. Na Androidu 17 a vyšším zůstává režim vypnutí. Katalog přidává pět identifikátorů omezených na ověřenou instalaci výrobce, šestý již obsahoval.

Na podporovaném realme otevře F4 správu InstantWeb na telefonu. Uživatel sám rozhodne o vypnutí, které maže data rychlých aplikací. AAD se nesnaží tuto volbu potvrzovat ani odvozovat stav služby ze stavu balíčku. Přehled F3 vysvětlí také ochranu magazínu s aktivitou HOME.

## Rozpoznání předinstalovaných aplikací na realme v AAD 1.3.1

Při testu české verze 1.3 na realme RMX5171 s Androidem 16 se po vypnutí Kalkulačky, zavření AAD a obnově shodovaly původní seznamy nainstalovaných, povolených a zakázaných aplikací i nastavení odečítače a hlasu. Kontrola ovládacích prvků a fokusu klávesnice neověřuje slyšitelnost řeči.

Na tomto telefonu chyběl u předinstalovaných zástupných balíčků Facebooku a Instagramu systémový příznak. Verze 1.3.1 ověřuje i původ na oddílu výrobce jen pro čtení, přesnou cestu k APK, metadata a stav spuštění. Alt+D umí tyto dva ověřené zástupce jen vypnout. Ostatní aplikace rozpoznané touto metodou mohou být nejvýše v ručním výběru Alt+R.

## Co nově umí AAD 1.3

Po načtení telefonu přes Alt+N otevřete klávesou F3 přehled pro App Market, aplikace Meta, prohlížeče a asistenty. Podle posledního načtení vysvětlí nabídku i důvody vynechání. F2 v seznamu popisuje změnu vybrané aplikace. Samotné načtení ani přehledy nic nevypínají.

- **Hlavní seznam** zahrnuje prověřené předinstalované aplikace. Alt+D zpracuje všechny doporučené, i nezaškrtnuté. Chcete-li některé zachovat, stiskněte Ctrl+A, mezerníkem odškrtněte výjimky a použijte Alt+V. Pokud používáte Facebook nebo Instagram, zvažte i ponechání služeb Meta. App Market na Realme a OPPO zajišťuje některé aktualizace výrobce. Při společném výběru se zpracují partnerské nabídky před obchodem.
- **Internet** a další podporované prohlížeče program nabídne až po ověření, že odkazy HTTP i HTTPS obsluhuje stejný jiný aktivní prohlížeč a lze určit aktuální systémovou komponentu WebView. Výchozí aplikaci ani WebView program neodebere. Před změnou si zálohujte záložky.
- **Rozšířený výběr** přes Alt+R nabízí další kladně hodnocené aplikace s ikonou v nabídce a samostatně ověřené asistenty. Každou položku označte mezerníkem a vypněte pomocí Alt+V. Hromadný výběr a Alt+D jsou zde nedostupné. Dalším Alt+R se vrátíte. Výběry se uchovávají zvlášť do nového načtení telefonu. Alt+O otevře obnovu.
- **Hlasoví asistenti** jako Breeno, Bixby nebo Mi AI mohou být v rozšířeném výběru, pokud je prokazatelně nastaven jiný aktivní asistent. Ochrana odečítačů, syntéz, hlasových dat a výchozích služeb má přednost. Nejednoznačné výsledky nepovolí zásah. AAD nemění výchozí aplikace ani nepřepíná asistenta.

Obě lokální databáze se vyhodnocují celé. Po sloučení 5 399 a 4 801 záznamů zbývá 5 440 jedinečných identifikátorů, s doplňkovými tituly 5 485. Kladné hodnocení, závislosti a ochrany dovolují dále zkoumat 2 301 položek, z toho 366 pro hlavní a 1 935 pro rozšířený výběr. Obě čísla jsou horní hranice napříč výrobci. Skutečná nabídka se zužuje podle telefonu, instalátoru, aktuálních rolí a služeb. Název aplikace na ploše sám o sobě nestačí.

## Novinky verze 1.2

### Reklamy na Xiaomi, Redmi a POCO

Po načtení telefonu otevřete z doporučení **Alt+X, Reklamy Xiaomi**. Zkontrolujte stav služeb a tabulátorem přejděte na „Vypnout dostupné reklamní služby“. Pokud nelze bezpečně nabídnout ani jednu službu, zůstane dostupný návod. Otevření okna nic nemění. Potvrzením spustíte osmivteřinové odpočítávání, které zrušíte klávesou Escape. Tato akce používá jen dostupné reklamní služby a ignoruje výběr v hlavním seznamu. Pro vypnutí jedné služby ji samostatně zaškrtněte v hlavním seznamu a stiskněte Alt+V. Alt+D zahrnuje i další doporučené aplikace.

- AAD kontroluje přesný název výrobce v telefonu a systémový původ balíčku. Zná `com.miui.msa.global` a `com.miui.systemAdSolution`. Oba balíčky musí projít společnými pravidly obou databází, kontrolou služeb a oprávnění. Názvy modelů ani částečná shoda nestačí.
- U těchto dvou služeb vždy používá [příkaz Androidu pro vypnutí](https://developer.android.com/tools/adb#pm) `pm disable-user --user 0`, včetně dávek na Androidu 9 až 16. Překontroluje výsledek a zapíše ho do protokolu Alt+P. Při zamítnutí se nepokouší balíček odinstalovat ani měnit ochrany telefonu. Alt+O umožní obnovu, včetně dřívějšího odebrání MSA verzí 1.1.1, pokud zůstala systémová kopie.
- Vypnutí reklamní služby může omezit část reklam. AAD nedokáže změřit jejich počet v jednotlivých aplikacích. [Xiaomi upozorňuje, že vypnutí personalizace nesníží počet reklam](https://www.mi.com/global/support/article/KA-12885/). Aplikace jako Zabezpečení a Čistič mají [samostatná nastavení doporučení](https://www.mi.com/global/support/faq/details/KA-492666/).
- Alt+X podle instalovaných aplikací nabídne návod také pro Motivy, Hudbu, Stažené soubory a Mi Prohlížeč. V telefonu lze podle verze systému odvolat autorizaci msa. [Přehled voleb v HyperOS včetně POCO](https://www.notebookcheck.net/How-to-turn-off-ads-on-Xiaomi-phones-quickly.1227806.0.html) popisuje i nastavení uvnitř aplikací. Ruční změny nejsou součástí obnovy AAD. Názvy a dostupnost přepínačů se liší podle firmwaru.

### Bezpečnost nevidomých uživatelů

AAD vynechává rozpoznané odečítače, hlasové syntézy a hlasová data i při hromadném čištění. Vedle kontrol názvu a funkcí balíčku chrání výslovně také [Huawei ScreenReader](https://consumer.huawei.com/en/sustainability/information-accessibility/) s identifikátorem `com.bjbyhd.screenreader_huawei`. Ochrana platí i při chybějícím záznamu této služby v odpovědi systému. Před každým příkazem obnovy se znovu ověří deklarace balíčku i chráněné služby. Nejasný stav dané aplikace vede k přeskočení a uchování záznamu. Selhání povinné kontroly zastaví další změny.

Vývoj počítá s více výrobci a co nejširším záběrem od aplikací výrobce po partnerské hry, reklamní služby a předinstalované kancelářské nástroje. Přítomnost v databázi není důvodem k automatickému zásahu. Simulace pokrývají také Huawei s Androidem a rodinu Xiaomi. U těchto výrobců zbývá ověřit reálná zařízení a hlasy.

## Opravy ve verzi 1.1.1

- Před odebráním i vypnutím každé položky se opakuje kontrola chráněných služeb a výchozích aplikací. Program zohlední i změnu výchozí hlasové syntézy během dávky. Kontroluje celý řádek stavu uživatele 0 včetně příznaků za údajem o povolení.
- Načtení porovná seznam nainstalovaných aplikací se seznamy aktivních a vypnutých. Po zásahu se ověří stav konkrétního balíčku v těchto třech seznamech a připojení telefonu. Při rozporu se práce zastaví a záznam o rozpracované změně zůstane dostupný. Po dokončení souběžných aktualizací je vhodné telefon načíst znovu.
- Duplicitní položky v přehledu obnovy zablokují zápis. Při chybě načtení obnovy zůstane zachován předchozí výběr.
- Escape při odpočtu zachová zvolený řádek i zaškrtnutí. Alt+D upozorní na zahrnutí nezaškrtnutých položek. F5 nepřesouvá zaměření a protokol obsahuje verzi programu i přeložené názvy aplikací.
- Při sestavení s testy se výstupní program nahradí až po úspěšném běhu kontrol.

## Změny ve verzi 1.1

Po načtení telefonu program zvolí postup podle hodnoty `ro.build.version.sdk`. Před každým zásahem znovu ověří připojení, uživatele a verzi systému. Při změně verze vyžaduje nové načtení přes Alt+N. Číslo verze není součástí klíče pro obnovu. Verze 1.1 přečte původní záznamy verze 1.0 i po aktualizaci telefonu.

- Od [Androidu 17, API 37](https://developer.android.com/about/versions/17/setup-sdk) používá AAD rovnou `pm disable-user --user 0`. Respektuje tak [omezení odebrání systémové aplikace pro jednotlivého uživatele v Androidu 17](https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r1/services/core/java/com/android/server/pm/PackageManagerShellCommand.java#2291). Pokud výrobce vypnutí odmítne a lze ověřit, že aplikace zůstala aktivní, program to zaznamená a pokračuje další položkou.
- Android 9 až 16, API 28 až 36, zachovává odebrání systémové aplikace přes `pm uninstall -k --user 0`. Při odmítnutí lze po nové bezpečnostní kontrole použít vypnutí, pokud tomu nebrání zásady telefonu. Běžné partnerské nabídky bez systémové kopie se jen vypínají. U ověřených, nikdy nespouštěných předinstalovaných APK z oddílu výrobce může AAD zkusit odebrání s kontrolou verze.
- F1 obsahuje oba postupy. V režimu vypínání se upraví názvy tlačítek, přístupný název seznamu, hlášení pro NVDA, podrobnosti na F2 a souhrn výsledků. Alt+V zpracuje zaškrtnuté, Alt+D všechny doporučené a Alt+O otevře obnovu.

## Sestavení

V kořeni tohoto balíčku na Windows spusťte v PowerShellu příkaz `./build.ps1 -Test`. Používá překladač csc z .NET Frameworku a systémové knihovny. Sestavení je offline. Výsledkem je české vydání v `dist/cs/AAD.exe` a anglické v `dist/en/AAD.exe`. V adresářích `build/cs` a `build/en` jsou pomocné testy a ukázka `Demo.exe` pro klávesnicovou kontrolu bez telefonu. Ukázka používá simulovaný seznam.

- Základních 362 kontrol v každém jazyce probíhá bez připojení k telefonu nebo k internetu. Ukázka rozhraní simuluje Android 16. Testy rozhraní vykonávají kód okna a kontrolují jeho stav. Skutečnou řeč odečítače je třeba posoudit poslechem.
- Všech 365 kontrol pro každé vydání spustí `./build.ps1 -Test -ToolsZip C:\cesta\platform-tools_r37.0.3-win.zip` po samostatném získání odpovídajícího archivu od Googlu. Tři doplňkové kontroly ověří lokální instalaci, verzi ADB a odmítnutí změněné kopie. Pracují v samostatných testovacích složkách.
- Schválený Google SDK Platform-Tools se při prvním použití stáhne zvlášť do místního profilu. Distribuce neobsahuje adb.exe ani fastboot.exe. Vybraná verze, zdroj HTTPS, SHA-256 archivu a povolené soubory s jednotlivými SHA-256 jsou v src/Tools.cs a data/google.hash. Ověření archivu probíhá před rozbalením. Licenční text pochází z repozitáře Android SDK. [Stažení a licenční podmínky](https://developer.android.com/tools/releases/platform-tools)
- Sestavení s parametrem `-Test` uloží výsledky do `build/cs/tests.txt` a `build/en/tests.txt`. Navíc porovná seznamy všech doporučitelných balíčků a zkusí obnovu změn z české verze v anglické a opačně. Testy ověřují odesílané příkazy, stav po změně, obnovu včetně záznamů verze 1.0, názvy ovládacích prvků a hlášení. Simulace hlavního seznamu na API 37 obsahuje 361 kandidátů. Tři z nich simulují chráněný odečítač, hlasovou syntézu a hlasová data. Zbývajících 358 se při testu vypne a znovu obnoví. Rozšířený výběr se ověřuje samostatně simulací všech 1 935 kandidátů, včetně náhrady tří z nich chráněnými službami a daty. Zbývá ověřit skutečné přiřazení ovladače a poslech přes NVDA.

## Databáze

Balíček obsahuje nezměněné verze dat k těmto revizím. Databáze mají společný původ a částečně se překrývají. Počty se nesčítají.

- [UAD-ng](https://github.com/Universal-Debloater-Alliance/universal-android-debloater-next-generation/tree/61fda8ba7b07aff0fb1351e705455ae3961fb868) od Universal Debloater Alliance a přispěvatelů. Soubor resources/assets/uad_lists.json je v data/uad_lists.json. Licence GNU GPL v3 v LICENSE.
- [Android Debloat List](https://github.com/MuntashirAkon/android-debloat-list/tree/10c82498154523d29ba0f268e4ab8316ab19c16b) od Muntashir Al-Islama a přispěvatelů. Pět seznamů v data/adl. Licence GNU AGPL v3 nebo novější v data/adl/COPYING.
- Soubor `data/rules.txt` doplňuje popisky, ověřená výchozí doporučení a identifikátory dalších titulů. Kandidáty poskytuje celé sjednocení databází. K názvům slouží soubory `lang/cs/names.txt` a `lang/en/names.txt`. Ovládací prvky a hlášení jsou v souborech `Ui.cs` ve stejných podsložkách. Znak plus připouští doplňkové tituly ověřené na Google Play i při chybějícím záznamu UAD. Odkaz na daný titul vznikne dosazením balíčku do https://play.google.com/store/apps/details?id=ID_BALICKU. Výslovný zákaz v kterékoli databázi má přednost. Pravidla se aktualizují novým sestavením. Stažený nový seznam sám o sobě nemůže přidat titul do hromadného čištění.
- Kontroly původu používají [INSTALL_REASON_DEVICE_SETUP](https://developer.android.com/reference/android/content/pm/PackageManager#INSTALL_REASON_DEVICE_SETUP). Instalační důvod nebo označení výrobce nemusí být dostupné u všech ROM. Samotné jméno obchodu nebo substring názvu aplikace nepostačí.
- Program je pod licencí GPL v3. Součást Android Debloat List má vlastní licenci uvedenou výše. Při dalším předání přiložte i kompletní zdrojový balíček.

## Bezpečnost a zásahy

Služby zpřístupnění, hlasové syntézy a datové aktivity jsou zjišťovány přes správce balíčků. Dále se kontrolují výchozí role, zabezpečená nastavení, UID a popis konkrétního balíčku. Při chybě povinného čtení se změny zastaví. Činnost je omezena na jediný ověřený telefon přes USB nebo Wi-Fi a uživatele 0. Před zápisem se znovu provede kontrola. Příkazy se sestavují výhradně z přesně povolených identifikátorů. Nedochází k automatickému odemykání bootloaderu, změnám zabezpečení ani restartům.

Před každou změnou se uloží záznam do `%LOCALAPPDATA%\AAD\obnova`. Pokud už existuje původní složka `%LOCALAPPDATA%\AndroidCisticka`, obě verze nadále používají její nástroje a podsložku `obnova`. Výsledek se ověří dalším načtením stavu. Obnova používá pro původní systémovou kopii `cmd package install-existing --user 0` a pro vypnutou aplikaci podle původního stavu `pm default-state --user 0` nebo `pm enable --user 0`. Záznam neobsahuje zálohu APK ani dat. Po továrním obnovení zařízení původní záznamy nepoužívejte.

Správce ovladačů používá Windows Update pro jedno chybějící rozhraní USB s kódem 28, konkrétní shodou ID a souhlasem uživatele. Dostupnost ovladačů závisí na výrobci a Windows Update. [Postup pro ovladače OEM](https://developer.android.com/studio/run/oem-usb)
