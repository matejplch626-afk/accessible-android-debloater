// Static, self-contained guides. Use the same text as the compiled F1 help.
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const root = path.resolve(process.argv[2]);
const css = fs.readFileSync(path.join(__dirname,'guide.css'),'utf8');
const read = file => fs.readFileSync(path.join(root,file),'utf8').trim().split(/\r?\n/);
const esc = s => s.replaceAll('&','&amp;').replaceAll('<','&lt;').replaceAll('>','&gt;');
// Keep punctuation beside the preceding word for continuous reading in NVDA.
// A shortcut before punctuation stays plain text, so copying it still works.
const keys = s => esc(s).replace(/\b((?:Alt|Ctrl)\+(?:F4|[A-Z])|F[1-6]|Escape)\b(?![.,])/g,'<kbd>$1</kbd>');
for(const lang of ['cs','en']){
 const cs = lang === 'cs';
 const t = (a,b) => cs?a:b;
 const [product,guide,by,...lines] = read(t('data/navod.txt','data/help.en.txt'));
 const blocks = lines.join('\n').split(/\n\n/);
 const [requirements,quick,inventory,updates,applyData,rollback,tools,wifi,connectWifi,what,a17,a9,denied,returnAdvice,returnExample,erase,eraseSteps,eraseScope,eraseTest,connection,conflict,origins,appInfo,partners,theme,media,games,instant,stubs,report,market,meta,browser,review,msIntro,msInfo,msSteps,msCaution,scope,criteria,protectedServices,caveats,after,ads,adsSteps,adPackages,motorola,samsung,colorVivo,channels,xiaomi,adOptions,protection,watches,watchExamples,watchTip,recovery,limits,driver,profile,sources] = blocks;
 assert.equal(blocks.length,61);
 assert.equal(product,'Accessible Android Debloater 1.6.0');
 assert(by.includes(t('Matěj Plch a Codex','Matej Plch and Codex')));
 const text = s=>s.split('\n').at(-1);
 const p = (...ps)=>ps.map(v=>'<p>'+keys(text(v).trim())+'</p>').join('\n');
 const h3 = (a,b)=>'<h3>'+esc(t(a,b))+'</h3>';
 const note = (a,b)=>'<p class="note"><strong>'+keys(t(a,b))+'</strong></p>';
 const steps = connection.split('\n').slice(1);
 assert.equal(steps.length,6);
 const ordered = arr=>'<ol>'+arr.map(step=>'<li>'+keys(step.replace(/^\d+\. /,''))+'</li>').join('\n')+'</ol>';
 const [drivers,end] = driver.split('\n').slice(1);
 assert(end && drivers.includes('Alt+U'));
 const sections = [];
 const section=(id,a,b,body)=>sections.push({id,title:t(a,b),body});
 const shortcuts=[
  ['Alt+N','Najít bloatware bez změn','Scan for bloatware without changing apps'],
  ['Alt+A','Zobrazit všechny aplikace včetně vypnutých','Browse all apps including disabled apps'],
  ['Ctrl+F','Přejít na hledání v přehledu všech aplikací','Search in All apps'],
  ['Alt+Y','Pouze vypínat v hlavním seznamu','Limit the main list to disabling'],
  ['Alt+B','Zkontrolovat databáze nebo vrátit předchozí sadu','Check databases or return to the previous set'],
  ['Alt+W','Otevřít Wi-Fi a nástroje ADB','Open Wi-Fi and ADB options'],
  ['Alt+L','Přejít do seznamu','Move to the app list'],
  [t('Šipky a mezerník','Arrows and Space'),'Procházet a zaškrtnout nebo odškrtnout položku','Browse and check or uncheck an app'],
  ['F2','Přečíst důvod a dopad změny','Read the reason and consequences'],
  ['F3','Zjistit, proč AAD některé aplikace nabízí nebo vynechává','Review why AAD lists or skips certain apps'],
  ['Ctrl+A','Zaškrtnout vše v hlavním seznamu','Check all apps in the main list'],
  ['Ctrl+U','Zrušit zaškrtnutí','Clear all checkboxes'],
  ['Alt+V','Zpracovat jen zaškrtnuté položky','Process checked apps only'],
  ['Alt+D','Zpracovat celý hlavní seznam nebo všechny položky v obnově','Process the entire main list or all entries in Recovery'],
  ['Escape','Zrušit odpočet nebo zastavit po právě probíhajícím kroku','Cancel the countdown or stop after the current step'],
  ['F5','Zopakovat stav bez přesunu kurzoru','Repeat status without moving focus'],
  ['Alt+P','Přečíst výsledek poslední dávky','Read the last batch report'],
  ['Alt+O','Otevřít nebo zavřít obnovu','Open or close Recovery'],
  ['Alt+E','Požádat o odebrání zaškrtnutých aplikací bez náhradního vypnutí','Request removal of checked apps without falling back to disabling'],
  ['Alt+J','Odebrat zaškrtnuté aplikace včetně místních dat po potvrzení','Remove checked apps and delete local data after confirmation'],
  ['Alt+R','Otevřít rozšířený výběr nebo se vrátit','Review more apps or return'],
  ['Alt+M','Otevřít volitelné aplikace Microsoftu nebo se vrátit','Open Optional Microsoft apps or return'],
  ['F6','Otevřít podrobnosti o aplikaci v telefonu, pokud je podporuje','Open app info on supported phones'],
  ['F4','Otevřít správu InstantWeb na podporovaném telefonu','Manage InstantWeb on supported phones'],
  ['Alt+X','Reklamy a doporučení na podporovaných telefonech','Ads and recommendations on supported phones'],
  ['Alt+U','Otevřít pomocníka ovladačů USB','Open the USB driver assistant'],
  ['F1','Otevřít nápovědu v AAD','Open help in AAD'],
  ['Alt+F4','Ukončit AAD po dokončení práce','Close AAD when it is idle']
 ];
 section('quickstart','Rychlý začátek s AAD 1.6.0','Getting started with AAD 1.6.0',p(quick,inventory));
 section('databases','Aktualizace databází','Database updates',p(updates,applyData,rollback));
 section('wireless','Wi-Fi a vlastní ADB','Wi-Fi and existing ADB',p(tools,wifi,connectWifi));
 section('connect','První připojení přes USB','First USB connection',
  p(requirements)+p(t('Rozbalte celý stažený ZIP. AAD.exe se spouští přímo z rozbalené složky pod běžným účtem Windows.','Extract the downloaded ZIP. Run AAD.exe from the extracted folder with your regular Windows account.'))+ordered(steps.slice(0,3)));
 section('select','Jak vybrat a změnit aplikace','Choose and change apps',
  note('Alt+V zpracuje jen zaškrtnuté aplikace. Alt+D zahrne i ty, které jste v hlavním seznamu odškrtli.','Alt+V processes checked apps only. Alt+D also includes apps you unchecked in the main list.')+
  p(caveats)+ordered(steps.slice(3))+h3('Další aplikace k ručnímu výběru','Review more apps individually')+p(review));
 section('erase','Když se aplikace po restartu vrací','When an app returns after a restart',p(erase,eraseSteps)+h3('Koho se změna týká','Who is affected')+p(eraseScope)+h3('Výsledek zkoušky na telefonu HONOR','Test on an HONOR phone')+p(eraseTest));
 section('microsoft','Volitelné aplikace Microsoftu','Optional Microsoft apps',p(msIntro,msInfo,msSteps,msCaution));
 section('keys','Přehled klávesových zkratek','Keyboard shortcuts',
  '<dl>'+shortcuts.map(([key,a,b])=>'<div><dt><kbd>'+esc(key)+'</kbd></dt><dd>'+esc(t(a,b))+'</dd></div>').join('\n')+'</dl>');
 section('recover','Obnova aplikací a dat','Recovery and its limits',
  p(recovery,limits)+note('Pokud původní instalační soubory v telefonu chybějí, Alt+O aplikaci nevrátí. Ruční změny z nastavení telefonu vraťte přímo v telefonu.','If the phone has no installation files left, Alt+O cannot bring the app back. Undo manual changes in the phone settings.')+p(after));
 section('voice','Ochrana odečítačů a hlasů','Screen reader and voice protection',p(protection,protectedServices));
 section('watches','Ochrana chytrých hodinek a náramků','Protecting smartwatches and fitness trackers',p(watches,watchExamples,watchTip));
 section('android','Odebrání a vypnutí podle verze Androidu','Removal and disabling by Android version',p(what,a9,a17,denied)+h3('Kdy dát přednost odebrání','When to choose removal')+p(returnAdvice,returnExample,appInfo));
 section('detection','Jak vznikají doporučení','How AAD makes recommendations',p(report,scope,criteria,origins));
 section('apps','Obchody, sociální sítě a další aplikace','Stores, social media and other apps',
  h3('Obchod výrobce a prohlížeč','Manufacturer store and browser')+p(market,browser)+h3('Facebook, Instagram a služby Meta','Facebook, Instagram and Meta services')+p(meta,stubs)+h3('Partnerské aplikace, motivy a multimédia','Partner apps, themes and media')+p(partners,theme,media));
 section('games','Hry a služba InstantWeb','Games and InstantWeb',
  p(games)+note('Potvrzení volby Zastavit v telefonu nenávratně vymaže související data rychlých aplikací.','Confirming Stop on the phone permanently deletes the associated quick app data.')+p(instant));
 section('ads','Reklamy a doporučení','Ads and recommendations',p(ads,adsSteps,adPackages)+
  h3('Nastavení podle výrobce','Manufacturer settings')+p(motorola,samsung,colorVivo,xiaomi,adOptions)+
  h3('Oznámení aplikací','App notifications')+p(channels));
 section('usb','Telefon se nezobrazuje nebo se kontrola zastavila','Phone not detected or scan interrupted',p(drivers,conflict));
 section('privacy','Ukončení práce a soukromí','Finishing up and privacy',p(end,profile));
 const refs = sources.split('\n');
 assert.equal(refs.length,12);
 const linkNames = [
  [2,'Universal Android Debloater Next Generation','Universal Android Debloater Next Generation'],
  [10,'Android Debloat List','Android Debloat List'],
  [3,'Nástroje Google SDK Platform-Tools','Google SDK Platform-Tools'],
  [4,'Ovladače USB od výrobců','Manufacturer USB drivers'],
  [5,'Doporučení v aplikacích Xiaomi','Xiaomi app recommendations'],
  [6,'Personalizace reklam u Xiaomi','Xiaomi ad personalisation'],
  [7,'Nastavení reklam v HyperOS','HyperOS advertising settings'],
  [8,'Zpřístupnění u Huawei','Huawei accessibility']
 ];
 const links = linkNames.map(([n,a,b])=>{
  assert(refs[n].startsWith('https://'));
  return '<li><a href="'+esc(refs[n])+'">'+esc(t(a,b))+'</a></li>';
 }).join('\n');
 section('sources','Autoři, zdroje a licence','Authors, sources and licences',
  p(by,t('Program je zdarma. Při dalším sdílení předejte celý ZIP včetně složky „Zdrojový kód a licence“. Obsahuje kompletní zdrojový kód AAD 1.6.0 pro oba jazyky a texty licencí.','AAD is free of charge. When sharing it, pass on the full ZIP including the “Source and licences” folder. It contains the complete AAD 1.6.0 source code for both editions and the licence texts.'),
    t('Kód AAD je pod licencí GNU GPL v3. Nástroje Google se stahují samostatně a platí pro ně podmínky Googlu.','AAD code is distributed under GNU GPL v3. Google tools are downloaded separately and are subject to Google’s terms.'),refs[1],refs[9])+
  h3('Další informace na webu','Further reading online')+'<ul>'+links+'</ul>');
 const toc = t('Obsah','Contents');
 const html = [
  '<!DOCTYPE html>','<html lang="'+lang+'"><head>','<meta charset="utf-8" />',
  '<meta name="viewport" content="width=device-width, initial-scale=1" />',
  '<title>'+esc(guide)+' · '+esc(product)+'</title>','<style>'+css+'</style></head><body>',
  '<header><p class="brow">'+esc(guide)+'</p><h1>'+esc(product)+'</h1><p class="author">'+esc(by)+'</p>',
  '<p class="summary">'+t('AAD je bezplatný program pro Windows, který pomáhá odebrat nebo vypnout nepotřebné aplikace dodané s telefonem. První kontrola nic nemaže.','AAD is a free Windows app that helps you remove or disable unwanted apps that came with your phone. The first scan does not change any apps.')+'</p>',
  '<p>'+t('V režimu prohlížení NVDA přejdete klávesou H na další nadpis a Shift+H na předchozí.','In NVDA browse mode, press H to go to the next heading or Shift+H to go back.')+'</p>',
  '<p class="skip"><a href="#quickstart">'+t('Přejít k ovládání','Skip to controls')+'</a></p></header>',
  '<nav aria-labelledby="contents"><h2 id="contents" tabindex="-1">'+toc+'</h2><ol>',
  ...sections.map(s=>'<li><a href="#'+s.id+'">'+esc(s.title)+'</a></li>'),
  '</ol></nav><main>',
  ...sections.map(s=>'<section><h2 tabindex="-1" id="'+s.id+'">'+esc(s.title)+'</h2>\n'+s.body+'\n<p class="back"><a href="#contents">'+t('Zpět na obsah','Back to contents')+'</a></p></section>'),
  '</main><footer><p>'+esc(product)+' · '+esc(by)+'</p></footer></body></html>'
 ].join('\r\n');
 assert(!html.includes('undefined'));
 assert(html.includes('<kbd>Alt+J</kbd>')&&html.includes('id="erase"'));
 assert(!/<\/(?:a|strong|em|kbd|code|span)>[.,]/i.test(html));
 assert(html.includes('<kbd>Alt+E</kbd>')&&html.includes('id="microsoft"')&&html.includes('<kbd>Alt+M</kbd>'));
 fs.writeFileSync(path.join(path.dirname(root),'guide.'+lang+'.html'),html,'utf8');
}
