# Accessible Android Debloater (AAD) 1.6.0

**[Read in English](README.md)**

**Stáhnout poslední stabilní vydání z GitHubu**

[Česky pro Windows (ZIP)](https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/AAD-CS.zip) · [Anglicky pro Windows (ZIP)](https://github.com/matejplch626-afk/accessible-android-debloater/releases/latest/download/AAD-EN.zip)

Autory aplikace jsou **Matěj Plch a Codex.**

[Česká příručka](data/navod.txt) · [English guide](data/help.en.txt)

## Jak začít s AAD 1.6.0

Pro vyzkoušení bez telefonu použijte po sestavení s testy soubor `build/cs/Demo.exe`. Ukázka má vlastní zkušební složku a model telefonu s Androidem 16. Změny na tomto modelu platí jen do ukončení. Program v `dist` naproti tomu pracuje s připojeným telefonem. Na realme 16 5G s Androidem 16 jsme v obou jazycích ověřili načtení a filtrování přes USB. Wi-Fi je experimentální a ověřili jsme ji zatím jen v simulaci. Testy rozhraní neověřují srozumitelnost hlasových hlášení NVDA.

Alt+N vyhledá bloatware bez provedení změn. V hlavním seznamu zaškrtněte aplikace mezerníkem. Alt+V zpracuje označené, Alt+D všechna doporučení včetně nezaškrtnutých. Alt+Y omezí hlavní seznam na vypínání. Chcete-li výhradně odebrat zaškrtnuté aplikace bez náhradního vypnutí, použijte Alt+E. F2 vysvětlí možnosti u konkrétní aplikace. Během osmi sekund odpočet zrušíte klávesou Escape. Alt+D nezahrnuje rozšířený výběr ani Microsoft. Od Androidu 17 AAD aplikace pouze vypíná.

Alt+A otevře přehled všech nainstalovaných balíčků hlavního uživatele. Hledejte podle názvu nebo označení a tabulátorem přejděte na filtr. F2 vysvětlí důvod. Enter v seznamu přejde na dostupnou položku v doporučeních, rozšířeném výběru, aplikacích Microsoftu nebo obnově. Přechod sám nic nezaškrtne. Změny mimo AAD nemají záznam obnovy.

Alt+W otevře připojení. Pro vlastní instalaci vyberte adb.exe verze 37.0.3 pro Windows. Program ověří tři soubory podle přiložených otisků a použije vlastní kopii. U [bezdrátového ladění](https://developer.android.com/tools/adb#wireless) na Androidu 11 a vyšším porovnejte s telefonem párovací i připojovací adresu a port. AAD používá krátkodobý kód přes standardní vstup. Při chybějících údajích o identitě, portu TLS, změně spojení nebo více zařízeních se práce zastaví. Podrobnosti jsou v F1.

Aplikace pro Windows 10 a 11 s .NET Framework 4.8 a telefon s Androidem od verze 9. Spouští se přímo soubor AAD.exe pod běžným uživatelským účtem. Návod je v souboru data/navod.txt a přímo v aplikaci pod F1. Pro první ověření na skutečném telefonu použijte Alt+N, zkontrolujte nabídku a přes F2 důvod doporučení. Zkuste jednu postradatelnou položku a její obnovení před použitím celé dávky.

## Kdy dát přednost odebrání

Vypnutá aplikace zůstává nainstalovaná. Pokud ji telefon sám znovu zapíná a vy ji nepotřebujete, zvažte odebrání přes Alt+E. AAD ji odebere pro hlavního uživatele. U systémové aplikace zůstane tovární kopie v telefonu. Výrobce může aplikaci při aktualizaci systému znovu nainstalovat nebo dodat pod jiným identifikátorem balíčku. Po aktualizaci doporučujeme novou kontrolu přes Alt+N.

Na telefonu HONOR Magic8 Lite s Androidem 16 jsme dvakrát vypnuli klávesnici SwiftKey i její konfigurační součást. Po každém restartu je telefon znovu zapnul. Když jsme oba balíčky odebrali pro hlavního uživatele, při dalším restartu se už nevrátily. Tento test ověřil chování po restartu. Vliv aktualizace systému jsme netestovali. Před odebráním klávesnice si ověřte, že máte nastavenou a funkční jinou klávesnici.

## Když se aplikace po restartu vrací

Alt+E požádá Android o zachování dat aplikace. Některé telefony pak po restartu aplikaci znovu nainstalují. Na Androidu 9 až 16 můžete u všech značek zvolit odebrání včetně místních dat. Nejdříve si uložte důležité poznámky, nahrávky a další soubory jinam. AAD osobní data nezálohuje. Alt+O je neobnoví.

V hlavním seznamu, rozšířeném výběru nebo mezi aplikacemi Microsoftu označte mezerníkem jen požadované aplikace. Klávesa F2 vysvětlí rozsah odebrání. Stiskněte Alt+J a šipkami si přečtěte souhrn. Tabulátorem přejdete nejprve na Zrušit, poté na Odebrat a smazat data. Po potvrzení máte osm sekund na zrušení klávesou Escape. AAD musí ověřit verzi každé aplikace. Při neúspěchu se ji nepokusí vypnout. Výsledek najdete přes Alt+P.

Obvykle se změna týká jen hlavního uživatele. Jestliže telefon výslovně označuje aplikaci jako odstranitelnou předinstalovanou součást, AAD může požádat o odebrání pro celé zařízení. Vyžaduje jediný uživatelský profil a jediný ověřený soubor APK na oddílu určeném jen ke čtení. Rozsah se dozvíte před potvrzením. Před odebráním pro celé zařízení AAD uloží instalační soubor do podsložky apk v místní složce AAD a porovná kontrolní součty SHA-256. Při chybě zálohy aplikaci neodebere. Cesta je v protokolu pod Alt+P. Rychlá obnova přes Alt+O nemusí fungovat. Záložní APK se automaticky neinstaluje.

Při zkoušce přes ADB na telefonu HONOR Magic8 Lite s Androidem 16 se po odebrání pro celé zařízení se zachováním dat po restartu vrátilo všech 17 sledovaných aplikací. Stejný postup bez zachování dat jsme nejprve vyzkoušeli na Kompasu. Po restartu zůstal odebraný. Po odebrání dalších 16 aplikací a dalším restartu se nevrátila žádná ze 17. Tovární soubory na systémových oddílech zůstaly nedotčené. Výsledek se může lišit podle výrobce, konkrétní aplikace i verze systému. Po aktualizaci spusťte novou kontrolu přes Alt+N.

## Volitelné aplikace Microsoftu

Po načtení telefonu přes Alt+N otevřete klávesami Alt+M samostatný seznam Microsoftu. Najdete tu například OneDrive, Outlook, Word, Microsoft 365, SwiftKey, Propojení s Windows a rozpoznané doprovodné služby. Seznam zahrnuje i vlastní instalace a vypnuté aplikace. Při zpracování všech doporučení přes Alt+D zůstanou položky Microsoftu beze změny.

Šipkami najděte aplikaci. F2 vysvětlí její původ a dostupné možnosti, F3 otevře přehled. Přes Alt+A je k dispozici také filtr Volitelné aplikace Microsoftu. Značka o ochraně nerozhoduje. U SwiftKey ověří AAD jinou povolenou výchozí klávesnici dostupnou i před prvním odemčením. U Propojení s Windows kontroluje mimo jiné aktivní přístup k oznámením, zpřístupnění a správu zařízení. Nerozpoznanou nebo právě potřebnou součást nelze zaškrtnout.

Mezerníkem zaškrtněte jednotlivé položky. Alt+V vypne zapnuté aplikace. Alt+E požádá o odebrání označených aplikací jen pro hlavního uživatele. U již vypnuté aplikace je k dispozici pouze odebrání, pokud projde kontrolami. Vybraná akce musí být dostupná pro všechny zaškrtnuté položky. Jinak upravte výběr. Ctrl+U zruší zaškrtnutí. Alt+D a Ctrl+A tu nejsou k dispozici. Dalším Alt+M se vrátíte. Při odchodu se výběr Microsoftu vymaže.

Nejdřív si uložte důležité soubory. OneDrive může přestat zálohovat fotky, Outlook přijímat poštu a synchronizovat kalendář. U položek bez systémové kopie ověřuje AAD před odebráním přes Alt+E také verzi. V samostatném dialogu vyjmenuje dotčené aplikace a vyžádá si souhlas. Výchozí volba je Ne. Obnova přes Alt+O nemusí být možná. Můžete přijít o data a aplikaci může být nutné znovu nainstalovat. Escape během osmi sekund zruší odpočet. Výsledky zkontrolujte přes Alt+P.

## Reklamy a doporučení v AAD 1.6

Po načtení telefonu pomocí Alt+N přejděte do hlavního seznamu doporučení. Zkratka Alt+X otevře okno Reklamy a doporučení. Je dostupné pro Xiaomi, Redmi, POCO, Motorolu, Samsung, realme, OPPO a vivo. Přečtěte si stav služeb a návod. Otevření okna nic nemění. Pokud AAD nenajde vhodnou službu, tlačítka pro vypnutí se nezobrazí.

Tabulátorem přejděte ke službám. Mezerníkem zaškrtněte služby. Alt+V vypne jen vybrané. Alt+D zahrne i nezaškrtnuté služby v tomto okně. Výběr v hlavním seznamu na tuto akci nemá vliv. Escape během osmi sekund akci zruší. Alt+P v hlavním okně otevře výsledek. Pro vrácení změn přes Alt+O zaškrtněte jen požadované služby a použijte Alt+V.

AAD u těchto služeb ověřuje výrobce, systémový původ, databáze a ochranu řeči. Vypíná je pouze pro hlavního uživatele i v hlavním seznamu. Počet reklam v aplikacích nedokáže měřit. Pokud telefon změnu odmítne, AAD omezení neobchází. Názvy a dostupnost voleb závisejí na zemi, operátorovi a verzi systému.

Motorola. MotoApps a Digital Turbine mohou nabízet další aplikace. Vypnutí ponechá již nainstalované aplikace v telefonu. Pokud vidíte obsah Glance, zkontrolujte v Nastavení část Plocha a zamčená obrazovka, dále Zamčená obrazovka a Glance. Vypnutím Glance skryjete také články a obrázky.

Samsung. AAD rozpoznává systémové nabídky AppCloud a Digital Turbine. Pokud se AppCloud hlásí jako domovská obrazovka, AAD dovolí pouze vypnutí ověřené varianty s aktivitou pro dokončení nastavení. Vyžaduje dokončené nastavení telefonu a výchozí plochu One UI Home. Při nejasném výsledku službu vynechá. V Galaxy Store můžete v Nastavení vypnout přijímání novinek a speciálních nabídek, pokud je tato volba dostupná. Zachovejte aktualizace. V Počasí ponechte výstrahy. Reklamu v předpovědi ani na odkazovaném webu nastavením oznámení neodstraníte.

Realme a OPPO. Samostatnou službu com.opos.ads lze při splnění podmínek vypnout. Magazín zamčené obrazovky má vlastní nastavení. Na realme může údaj pictorial_enable naznačovat vypnuté zobrazování i při povoleném balíčku. AAD tento údaj nemění. Na vivo zkontrolujte podle dostupnosti Magazín nebo Plakát zamčené obrazovky a nabídky V-Appstore. Pro vivo zatím AAD nabízí návod a přístup do nastavení oznámení.

Pokud je v okně seznam aplikací pro nastavení oznámení, vyberte aplikaci šipkami a otevřete její oznámení v telefonu. Na telefonu vypněte pouze samostatnou kategorii reklamních nabídek. Pokud ji nepoznáte, ponechte nastavení beze změny. Ruční změny vraťte na telefonu. Potom opakujte Alt+N.

Xiaomi, Redmi a POCO. AAD kontroluje služby com.miui.msa.global a com.miui.systemAdSolution a nabízí návod podle nalezených aplikací. Vypnutí personalizace reklam samo o sobě nesnižuje jejich počet.

- U těchto dvou služeb vždy používá [příkaz Androidu pro vypnutí](https://developer.android.com/tools/adb#pm) `pm disable-user --user 0`, včetně dávek na Androidu 9 až 16. Překontroluje výsledek a zapíše ho do protokolu Alt+P. Při zamítnutí se nepokouší balíček odinstalovat ani měnit ochrany telefonu. Alt+O umožní obnovu, včetně dřívějšího odebrání MSA verzí 1.1.1, pokud zůstala systémová kopie.
- Vypnutí reklamní služby může omezit část reklam. AAD nedokáže změřit jejich počet v jednotlivých aplikacích. [Xiaomi upozorňuje, že vypnutí personalizace nesníží počet reklam.](https://www.mi.com/global/support/article/KA-12885/) Aplikace jako Zabezpečení a Čistič mají [samostatná nastavení doporučení.](https://www.mi.com/global/support/faq/details/KA-492666/)
- Alt+X podle instalovaných aplikací nabídne návod také pro Motivy, Hudbu, Stažené soubory a Mi Prohlížeč. V telefonu lze podle verze systému odvolat autorizaci msa. [Přehled voleb v HyperOS včetně POCO](https://www.notebookcheck.net/How-to-turn-off-ads-on-Xiaomi-phones-quickly.1227806.0.html) popisuje i nastavení uvnitř aplikací. Ruční změny nejsou součástí obnovy AAD. Názvy a dostupnost přepínačů se liší podle firmwaru.

## Ochrana chytrých hodinek a náramků

Máte hodinky Garmin a telefon Samsung? Na značce telefonu nezáleží. AAD automaticky vynechá rozpoznané aplikace pro správu chytrých hodinek a náramků, jejich zásuvné moduly a služby pro spojení a synchronizaci. Ochrana platí pro automatické i ruční akce, dokonce i po aktualizaci databází a při odpojených hodinkách.

Mezi příklady patří Galaxy Wearable, Samsung Health, Mi Fitness, Zepp, Zepp Life, Moto Watch, Origin Health od viva, Garmin Connect, Huawei Health, HONOR Health, OHealth, realme Link, Google Pixel Watch, Fitbit, Polar Flow, Suunto, COROS, Gadgetbridge a aplikace pro dětské hodinky. AAD ověřuje místní seznam a údaje Androidu o profilu hodinek. Samotná služba pro připojení počítače nebo jiného příslušenství nestačí. Novou či neznámou aplikaci nemusí AAD rozpoznat.

Po kontrole telefonu otevřete klávesami Alt+A přehled všech aplikací. Vyhledejte aplikaci podle názvu nebo názvu balíčku. Ve filtru Chráněné si pomocí F2 přečtěte důvod ochrany. Pokud aplikaci dříve změnil AAD, zkontrolujte přes Alt+O možnosti obnovy.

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

Po načtení telefonu přes Alt+N otevřete klávesou F3 přehled pro App Market, aplikace Meta, prohlížeče, asistenty a aplikace Microsoftu. Podle posledního načtení vysvětlí nabídku i důvody vynechání. F2 v seznamu popisuje změnu vybrané aplikace. Samotné načtení ani přehledy nic nevypínají.

- **Hlavní seznam** zahrnuje prověřené předinstalované aplikace. Alt+D zpracuje všechny doporučené, i nezaškrtnuté. Chcete-li některé zachovat, stiskněte Ctrl+A, mezerníkem odškrtněte výjimky a použijte Alt+V. Pokud používáte Facebook nebo Instagram, zvažte i ponechání služeb Meta. App Market na Realme a OPPO zajišťuje některé aktualizace výrobce. Při společném výběru se zpracují partnerské nabídky před obchodem.
- **Internet** a další podporované prohlížeče program nabídne až po ověření, že odkazy HTTP i HTTPS obsluhuje stejný jiný aktivní prohlížeč a lze určit aktuální systémovou komponentu WebView. Výchozí aplikaci ani WebView program neodebere. Před změnou si zálohujte záložky.
- Alt+R otevře rozšířený výběr. Zahrnuje například YouTube Music, Google Home, Meet a na některých telefonech HONOR také Návrhy AI, Magic Portal, překladač, asistenta záznamů, hledání a další součásti včetně služeb bez ikony. U asistentů jako Breeno, Bixby nebo Mi AI musí AAD rozpoznat jiného nastaveného asistenta. Přečtěte si podrobnosti přes F2. Mezerníkem vyberte položky. Alt+V je vypne, Alt+E požádá o jejich odebrání. Již vypnuté aplikace, u nichž je dostupné odebrání, nemusíte zapínat. Alt+D ani Ctrl+A tu nefungují. Další Alt+R vás vrátí zpět.
- **Hlasoví asistenti** jako Breeno, Bixby nebo Mi AI mohou být v rozšířeném výběru, pokud je prokazatelně nastaven jiný aktivní asistent. Ochrana odečítačů, syntéz, hlasových dat a výchozích služeb má přednost. Nejednoznačné výsledky nepovolí zásah. AAD nemění výchozí aplikace ani nepřepíná asistenta.

Obě vestavěné databáze obsahují 5 399 a 4 801 záznamů. Po sloučení zbývá 5 440 jedinečných identifikátorů, s doplňkovými tituly 5 499. K dalším kontrolám může postoupit 2 317 položek napříč výrobci. Počet zahrnuje i záznamy důležité pro obnovu. O nabídce rozhoduje původ aplikace, její role, ochrana přístupnosti, profil hodinek a aktuální stav v telefonu.

## Novinky verze 1.2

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

- Od [Androidu 17, API 37](https://developer.android.com/about/versions/17/setup-sdk) používá AAD rovnou `pm disable-user --user 0`. Respektuje tak [omezení odebrání systémové aplikace pro jednotlivého uživatele v Androidu 17.](https://android.googlesource.com/platform/frameworks/base/+/refs/tags/android-17.0.0_r1/services/core/java/com/android/server/pm/PackageManagerShellCommand.java#2291) Pokud výrobce vypnutí odmítne a lze ověřit, že aplikace zůstala aktivní, program to zaznamená a pokračuje další položkou.
- Android 9 až 16, API 28 až 36, zachovává odebrání systémové aplikace přes `pm uninstall -k --user 0`. V hlavním seznamu mohou Alt+V a Alt+D po odmítnutí zkusit vypnutí. Běžné partnerské nabídky tyto dvě volby jen vypínají. U Alt+E se náhradní vypnutí nepoužívá. Před odebráním aplikace bez systémové kopie přes Alt+E je vyžadován zvláštní souhlas a ověření verze.
- F1 obsahuje oba postupy. V režimu vypínání se upraví názvy tlačítek, přístupný název seznamu, hlášení pro NVDA, podrobnosti na F2 a souhrn výsledků. Alt+V zpracuje zaškrtnuté, Alt+D všechny doporučené a Alt+O otevře obnovu.

## Sestavení

V kořeni tohoto balíčku na Windows spusťte v PowerShellu příkaz `./build.ps1 -Test`. Používá překladač csc z .NET Frameworku a systémové knihovny. Sestavení je offline. Výsledkem je české vydání v `dist/cs/AAD.exe` a anglické v `dist/en/AAD.exe`. V adresářích `build/cs` a `build/en` jsou pomocné testy a ukázka `Demo.exe` pro klávesnicovou kontrolu bez telefonu. Ukázka používá simulovaný seznam.

- Základních 566 kontrol v každém jazyce probíhá bez připojení k telefonu nebo k internetu. Ukázka rozhraní simuluje Android 16. Testy rozhraní vykonávají kód okna a kontrolují jeho stav. Skutečnou řeč odečítače je třeba posoudit poslechem.
- Všech 569 kontrol pro každé vydání spustí `./build.ps1 -Test -ToolsZip C:\cesta\platform-tools_r37.0.3-win.zip` po samostatném získání odpovídajícího archivu od Googlu. Tři doplňkové kontroly ověří lokální instalaci, verzi ADB a odmítnutí změněné kopie. Pracují v samostatných testovacích složkách.
- Schválený Google SDK Platform-Tools se při prvním použití stáhne zvlášť do místního profilu. Distribuce neobsahuje adb.exe ani fastboot.exe. Vybraná verze, zdroj HTTPS, SHA-256 archivu a povolené soubory s jednotlivými SHA-256 jsou v src/Tools.cs a data/google.hash. Ověření archivu probíhá před rozbalením. Licenční text pochází z repozitáře Android SDK. [Stažení a licenční podmínky](https://developer.android.com/tools/releases/platform-tools)
- Sestavení s parametrem `-Test` uloží výsledky do `build/cs/tests.txt` a `build/en/tests.txt`. Navíc porovná seznamy všech doporučitelných balíčků a zkusí obnovu změn z české verze v anglické a opačně. Testy ověřují odesílané příkazy, stav po změně, obnovu včetně záznamů verze 1.0, názvy ovládacích prvků a hlášení. Testy pokrývají také rozdíly mezi Alt+V a Alt+E, změnu role klávesnice během výběru a obnovu původně vypnutých aplikací. Odezvu skutečného odečítače je třeba posoudit poslechem.

## Databáze

Balíček obsahuje nezměněné verze dat k těmto revizím. Databáze mají společný původ a částečně se překrývají. Počty se nesčítají.

- [UAD-ng](https://github.com/Universal-Debloater-Alliance/universal-android-debloater-next-generation/tree/61fda8ba7b07aff0fb1351e705455ae3961fb868) od Universal Debloater Alliance a přispěvatelů. Soubor resources/assets/uad_lists.json je v data/uad_lists.json. Licence GNU GPL v3 v LICENSE.
- [Android Debloat List](https://github.com/MuntashirAkon/android-debloat-list/tree/10c82498154523d29ba0f268e4ab8316ab19c16b) od Muntashir Al-Islama a přispěvatelů. Pět seznamů v data/adl. Licence GNU AGPL v3 nebo novější v data/adl/COPYING.
- Soubor `data/rules.txt` doplňuje popisky, ověřená výchozí doporučení a identifikátory dalších titulů. Kandidáty poskytuje celé sjednocení databází. K názvům slouží soubory `lang/cs/names.txt` a `lang/en/names.txt`. Ovládací prvky a hlášení jsou v souborech `Ui.cs` ve stejných podsložkách. Znak plus připouští doplňkové tituly ověřené na Google Play i při chybějícím záznamu UAD. Odkaz na daný titul vznikne dosazením balíčku do https://play.google.com/store/apps/details?id=ID_BALICKU. Výslovný zákaz v kterékoli databázi má přednost. Pravidla se aktualizují novým sestavením. Stažený nový seznam sám o sobě nemůže přidat titul do hromadného čištění.
- Při ověření původu AAD používá údaj `INSTALL_REASON_DEVICE_SETUP` popsaný v [dokumentaci Androidu.](https://developer.android.com/reference/android/content/pm/PackageManager#INSTALL_REASON_DEVICE_SETUP) Instalační důvod nebo označení výrobce nemusí být dostupné u všech ROM. Samotné jméno obchodu nebo substring názvu aplikace nepostačí.
- Program je pod licencí GPL v3. Součást Android Debloat List má vlastní licenci uvedenou výše. Při dalším předání přiložte i kompletní zdrojový balíček.

## Bezpečnost a zásahy

Služby zpřístupnění, hlasové syntézy a datové aktivity jsou zjišťovány přes správce balíčků. Dále se kontrolují výchozí role, zabezpečená nastavení, UID a popis konkrétního balíčku. Při chybě povinného čtení se změny zastaví. Činnost je omezena na jediný ověřený telefon přes USB nebo Wi-Fi a uživatele 0. Před zápisem se znovu provede kontrola. Příkazy se sestavují výhradně z přesně povolených identifikátorů. Nedochází k automatickému odemykání bootloaderu, změnám zabezpečení ani restartům.

Před každou změnou se uloží záznam do `%LOCALAPPDATA%\AAD\obnova`. Pokud už existuje původní složka `%LOCALAPPDATA%\AndroidCisticka`, obě verze nadále používají její nástroje a podsložku `obnova`. Výsledek se ověří dalším načtením stavu. Obnova používá pro původní systémovou kopii `cmd package install-existing --user 0` a pro vypnutou aplikaci podle původního stavu `pm default-state --user 0` nebo `pm enable --user 0`. Záznam neobsahuje zálohu APK ani dat. Po továrním obnovení zařízení původní záznamy nepoužívejte. Pokud AAD aplikaci vypnulo, obnova ji znovu povolí. Po odebrání se ji pokusí obnovit ze systémové kopie. Byla-li vypnutá už před prvním zásahem AAD, pokusí se ji vrátit vypnutou. Pokud ji dříve vypnulo samotné AAD a poté jste ji v AAD odebrali, vrací se k původnímu zapnutému stavu. Záznam změn není záloha. Nelze zaručit stejnou verzi, přihlášení ani všechna data. Bez systémové kopie může být nutná nová instalace.

Správce ovladačů používá Windows Update pro jedno chybějící rozhraní USB s kódem 28, konkrétní shodou ID a souhlasem uživatele. Dostupnost ovladačů závisí na výrobci a Windows Update. [Postup pro ovladače OEM](https://developer.android.com/studio/run/oem-usb)
