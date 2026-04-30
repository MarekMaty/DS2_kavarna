-- =============================================================================
-- kavarna_pkg – Oracle balíček s uloženou procedurou create_objednavka
--
-- Voláno z aplikační vrstvy (C# / Oracle.ManagedDataAccess) pomocí
-- PLSQLAssociativeArray parametrů pro předání položek objednávky.
--
-- Spuštění: přihlaste se jako uživatel kavarna a spusťte tento skript.
-- =============================================================================

CREATE OR REPLACE PACKAGE kavarna_pkg AS

    -- Typy asociativních polí – musí být v hlavičce balíčku, aby je ODP.NET viděl
    TYPE t_number_array   IS TABLE OF NUMBER        INDEX BY PLS_INTEGER;
    TYPE t_varchar2_array IS TABLE OF VARCHAR2(500) INDEX BY PLS_INTEGER;

    PROCEDURE create_objednavka(
        p_zakaznik_id   IN  NUMBER,          -- NULL pro neregistrovaného zákazníka
        p_smena_id      IN  NUMBER,
        p_napoj_ids     IN  t_number_array,  -- pole napoj_id položek
        p_mnozstvi      IN  t_number_array,  -- pole množství (paralelní s p_napoj_ids)
        p_spec_poz      IN  t_varchar2_array,-- pole speciálních požadavků
        p_poznamka      IN  VARCHAR2,
        o_objednavka_id OUT NUMBER,          -- nové ID objednávky (při úspěchu)
        o_cena_celkem   OUT NUMBER,          -- celková cena (při úspěchu)
        o_chyba         OUT VARCHAR2         -- NULL = úspěch, jinak kód chyby
    );

END kavarna_pkg;
/

CREATE OR REPLACE PACKAGE BODY kavarna_pkg AS

    PROCEDURE create_objednavka(
        p_zakaznik_id   IN  NUMBER,
        p_smena_id      IN  NUMBER,
        p_napoj_ids     IN  t_number_array,
        p_mnozstvi      IN  t_number_array,
        p_spec_poz      IN  t_varchar2_array,
        p_poznamka      IN  VARCHAR2,
        o_objednavka_id OUT NUMBER,
        o_cena_celkem   OUT NUMBER,
        o_chyba         OUT VARCHAR2
    ) IS
        v_smena        SMENY%ROWTYPE;
        v_napoj        NAPOJE%ROWTYPE;
        v_cena_celkem  NUMBER := 0;

        e_neaktivni_smena        EXCEPTION;
        e_neaktivni_napoj        EXCEPTION;
        e_nedostatek_ingredienci EXCEPTION;
    BEGIN
        o_chyba         := NULL;
        o_objednavka_id := NULL;
        o_cena_celkem   := NULL;

        -- 1) Ověření směny – musí být dnešní
        BEGIN
            SELECT * INTO v_smena
            FROM   SMENY
            WHERE  smena_id   = p_smena_id
              AND  datum_smeny = TRUNC(SYSDATE);
        EXCEPTION
            WHEN NO_DATA_FOUND THEN RAISE e_neaktivni_smena;
        END;
        IF v_smena.aktivni = 0 THEN
            RAISE e_neaktivni_smena;
        END IF;

        -- 2) Pro každou položku: ověření nápoje + dostupnost ingrediencí
        FOR i IN 1 .. p_napoj_ids.COUNT LOOP

            BEGIN
                SELECT * INTO v_napoj
                FROM   NAPOJE
                WHERE  napoj_id = p_napoj_ids(i);
            EXCEPTION
                WHEN NO_DATA_FOUND THEN
                    o_chyba := 'NO_DATA_FOUND: Nápoj ID=' || p_napoj_ids(i) || ' nenalezen.';
                    ROLLBACK;
                    RETURN;
            END;

            IF v_napoj.aktivni = 0 THEN
                RAISE e_neaktivni_napoj;
            END IF;

            -- Kontrola dostupnosti všech ingrediencí receptu
            FOR rec IN (
                SELECT ri.ingredience_id,
                       ri.mnozstvi * p_mnozstvi(i) AS potreba,
                       ing.skladem
                FROM   RECEPTY_INGREDIENCE ri
                JOIN   INGREDIENCE ing ON ing.ingredience_id = ri.ingredience_id
                WHERE  ri.napoj_id = p_napoj_ids(i)
            ) LOOP
                IF rec.potreba > rec.skladem THEN
                    RAISE e_nedostatek_ingredienci;
                END IF;
            END LOOP;

            v_cena_celkem := v_cena_celkem + v_napoj.cena_fiksni * p_mnozstvi(i);

        END LOOP;

        -- 3) Vložení hlavičky objednávky
        INSERT INTO OBJEDNAVKY(zakaznik_id, smena_id, datum_objednavky,
                               cena_celkem, stav, poznamka)
        VALUES (p_zakaznik_id, p_smena_id, SYSTIMESTAMP,
                v_cena_celkem, 'pending', p_poznamka)
        RETURNING objednavka_id INTO o_objednavka_id;

        -- 4) Vložení položek + odepsání ingrediencí ze skladu
        FOR i IN 1 .. p_napoj_ids.COUNT LOOP

            INSERT INTO POLOZKY_OBJEDNAVKY(objednavka_id, napoj_id,
                                           mnozstvi, specialni_pozadavky)
            VALUES (o_objednavka_id, p_napoj_ids(i),
                    p_mnozstvi(i), NULLIF(p_spec_poz(i), ''));

            -- Odepsání ingrediencí ze skladu (pro všechny ingredience receptu daného nápoje)
            UPDATE INGREDIENCE ing
            SET    skladem = skladem - (
                       SELECT ri.mnozstvi * p_mnozstvi(i)
                       FROM   RECEPTY_INGREDIENCE ri
                       WHERE  ri.napoj_id       = p_napoj_ids(i)
                         AND  ri.ingredience_id  = ing.ingredience_id)
            WHERE  ing.ingredience_id IN (
                       SELECT ingredience_id
                       FROM   RECEPTY_INGREDIENCE
                       WHERE  napoj_id = p_napoj_ids(i));

        END LOOP;

        o_cena_celkem := v_cena_celkem;
        COMMIT;

    EXCEPTION
        WHEN e_neaktivni_smena THEN
            o_chyba := 'NEAKTIVNI_SMENA: Směna pro dnešní den není aktivní.';
            ROLLBACK;
        WHEN e_neaktivni_napoj THEN
            o_chyba := 'NEAKTIVNI_NAPOJ: Nápoj není v aktuálním menu.';
            ROLLBACK;
        WHEN e_nedostatek_ingredienci THEN
            o_chyba := 'NEDOSTATEK_INGREDIENCI: Nedostatek ingrediencí na skladě.';
            ROLLBACK;
        WHEN OTHERS THEN
            o_chyba := 'OTHERS: ' || SQLERRM;
            ROLLBACK;
    END create_objednavka;

END kavarna_pkg;
/
