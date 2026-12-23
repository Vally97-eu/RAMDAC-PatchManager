# 0.6.0-alpha.2 · Interfaccia e inventario

Punto di partenza verificato bfa5dd5, [rapporto alpha.1](ALPHA-01.md). Prima consegna intatta in Releases/0.6.0-alpha.1.

## Ripresa 2A · 10919e9

15 prove sintetiche mirate /test superate sulla lettura e interpretazione, compilatore Framework64 con avvisi come errori. U01 copre ruoli 4 e 5, ospite e host insieme, host senza VM, sola traccia vmms, negazione WMI e conflitto con il controllo operativo. U02 comprende Caption assente, servizi distinti dai ruoli, volumi, fonte lenta e dati parziali. Gli ID delle funzionalità seguono [Win32_ServerFeature](https://learn.microsoft.com/en-us/windows/win32/wmisdk/win32-serverfeature). Il riconoscimento di una VM è euristico.

Otto fonti locali in parallelo con attesa di cinque secondi ciascuna. Una richiesta nativa scaduta può terminare in background. Le ulteriori letture della stessa fonte non si accumulano. Da confrontare in laboratorio con i provider reali, i privilegi limitati, i punti di montaggio e la virtualizzazione annidata. Prossimo passo 2B, collegamento alla guida e prove dei comandi.
