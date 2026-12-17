using System.Collections.Generic;

namespace OC2ModSettings
{
    internal static partial class Texts
    {
        private static void AddCommon(Dictionary<UiText, string[]> t)
        {
            // English, French, Italian, German, Spanish, Russian, Brazilian, Polish, Chinese, Japanese, Korean, ChineseTraditional.
            t.Add(UiText.Title, new string[] { "MOD Settings", "Paramètres des mods", "Impostazioni mod", "Mod-Einstellungen", "Ajustes de mods", "Настройки модов", "Configurações de mods", "Ustawienia modów", "MOD 设置", "MOD 設定", "모드 설정", "MOD 設定" });
            t.Add(UiText.PanelTitle, new string[] { "MOD Settings Panel", "Paramètres des mods", "Impostazioni mod", "Mod-Einstellungen", "Ajustes de mods", "Настройки модов", "Configurações de mods", "Ustawienia modów", "MOD 设置面板", "MOD 設定パネル", "모드 설정 패널", "MOD 設定面板" });
            t.Add(UiText.Search, new string[] { "Search current MOD…", "Rechercher dans ce mod…", "Cerca nella mod attuale…", "Aktuellen Mod durchsuchen…", "Buscar en este mod…", "Поиск в текущем моде…", "Buscar neste mod…", "Szukaj w bieżącym modzie…", "搜索当前 MOD…", "現在の MOD を検索…", "현재 모드 검색…", "搜尋目前 MOD…" });
            t.Add(UiText.Advanced, new string[] { "Show advanced", "Options avancées", "Mostra opzioni avanzate", "Erweiterte Optionen", "Mostrar opciones avanzadas", "Расширенные настройки", "Mostrar opções avançadas", "Opcje zaawansowane", "显示高级项", "詳細設定を表示", "고급 설정 표시", "顯示進階項目" });
            t.Add(UiText.Defaults, new string[] { "Restore defaults", "Valeurs par défaut", "Ripristina predefiniti", "Standardwerte", "Restablecer valores", "По умолчанию", "Restaurar padrões", "Przywróć domyślne", "恢复默认", "初期値に戻す", "기본값 복원", "還原預設值" });
            t.Add(UiText.Empty, new string[] { "No matching settings", "Aucun paramètre trouvé", "Nessuna impostazione trovata", "Keine passenden Einstellungen", "No se encontraron ajustes", "Настройки не найдены", "Nenhuma configuração encontrada", "Nie znaleziono ustawień", "没有匹配的设置", "一致する設定がありません", "일치하는 설정이 없습니다", "沒有符合的設定" });
            t.Add(UiText.Confirm, new string[] { "Confirm", "Confirmer", "Conferma", "Bestätigen", "Confirmar", "Подтвердить", "Confirmar", "Potwierdź", "确认", "決定", "확인", "確認" });
            t.Add(UiText.Cancel, new string[] { "Cancel", "Annuler", "Annulla", "Abbrechen", "Cancelar", "Отмена", "Cancelar", "Anuluj", "取消", "キャンセル", "취소", "取消" });
            t.Add(UiText.Clear, new string[] { "Clear", "Effacer", "Cancella", "Löschen", "Borrar", "Очистить", "Limpar", "Wyczyść", "清空", "クリア", "지우기", "清除" });
            t.Add(UiText.Close, new string[] { "Close", "Fermer", "Chiudi", "Schließen", "Cerrar", "Закрыть", "Fechar", "Zamknij", "关闭", "閉じる", "닫기", "關閉" });
            t.Add(UiText.Refresh, new string[] { "Refresh", "Actualiser", "Aggiorna", "Aktualisieren", "Actualizar", "Обновить", "Atualizar", "Odśwież", "刷新", "更新", "새로 고침", "重新整理" });
            t.Add(UiText.Loading, new string[] { "Loading MOD settings…", "Chargement des paramètres…", "Caricamento impostazioni mod…", "Mod-Einstellungen werden geladen…", "Cargando ajustes de mods…", "Загрузка настроек модов…", "Carregando configurações de mods…", "Wczytywanie ustawień modów…", "正在读取 MOD 设置…", "MOD 設定を読み込み中…", "모드 설정 불러오는 중…", "正在讀取 MOD 設定…" });
            t.Add(UiText.Pin, new string[] { "Pin", "Épingler", "Fissa", "Anheften", "Fijar", "Закрепить", "Fixar", "Przypnij", "置顶", "ピン留め", "고정", "置頂" });
            t.Add(UiText.ChooseMod, new string[] { "Select a MOD on the left to configure it.", "Sélectionnez un mod à gauche pour le configurer.", "Seleziona a sinistra la mod da configurare.", "Wähle links einen Mod zum Konfigurieren aus.", "Selecciona a la izquierda el mod que quieras configurar.", "Выберите мод слева, чтобы настроить его.", "Selecione à esquerda o mod que deseja configurar.", "Wybierz mod po lewej, aby go skonfigurować.", "请在左侧选择需要设置的 MOD", "左側から設定する MOD を選んでください。", "왼쪽에서 설정할 모드를 선택하세요.", "請在左側選擇要設定的 MOD" });
            t.Add(UiText.BackToMods, new string[] { "MOD list", "Liste des mods", "Elenco mod", "Mod-Liste", "Lista de mods", "Список модов", "Lista de mods", "Lista modów", "MOD 列表", "MOD 一覧", "모드 목록", "MOD 清單" });
            t.Add(UiText.Unpin, new string[] { "Unpin", "Retirer l’épingle", "Rimuovi pin", "Lösen", "Desfijar", "Открепить", "Desafixar", "Odepnij", "取消置顶", "ピン留めを解除", "고정 해제", "取消置頂" });
        }
    }
}
