using System.Text;
using Eiphorus.Application.DTOs.Chat;
using Eiphorus.Application.Interfaces;
using Eiphorus.Domain.Entities;
using Eiphorus.Domain.Enums;
using Eiphorus.Domain.Interfaces;

namespace Eiphorus.Application.Services;

/// <summary>
/// Eiphorus Airlines multilingual chatbot.
/// Fuzzy intent matching, Levenshtein tolerance, auto language detection,
/// language-switch commands. Terminology: oturacaq, baqaj.
/// </summary>
public class ChatService : IChatService
{
    private readonly IChatRepository _chatRepository;

    public ChatService(IChatRepository chatRepository)
        => _chatRepository = chatRepository;

    // ── Public: SendMessage ──────────────────────────────────────────────────
    public async Task<ChatResponse> SendMessageAsync(
        ChatRequest request, string? userId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
            throw new ArgumentException("Message cannot be empty.");

        var sessionId = request.SessionId ?? Guid.NewGuid().ToString();

        ChatConversation conversation;
        if (request.ConversationId.HasValue)
            conversation =
                await _chatRepository.GetConversationAsync(request.ConversationId.Value, ct)
                ?? await _chatRepository.CreateConversationAsync(userId, sessionId, ct);
        else
            conversation = await _chatRepository.CreateConversationAsync(userId, sessionId, ct);

        var lang = DetectLanguage(request.Message, request.PreferredLanguage);

        await _chatRepository.AddMessageAsync(new ChatMessage
        {
            ConversationId = conversation.Id,
            Role           = MessageRole.User,
            Content        = request.Message.Trim(),
            DetectedLanguage = lang,
            SentAt         = DateTime.UtcNow
        }, ct);

        var (reply, replyLang) = GenerateReply(request.Message, lang);

        await _chatRepository.AddMessageAsync(new ChatMessage
        {
            ConversationId = conversation.Id,
            Role           = MessageRole.Assistant,
            Content        = reply,
            DetectedLanguage = replyLang,
            SentAt         = DateTime.UtcNow
        }, ct);

        var history = await _chatRepository.GetRecentMessagesAsync(conversation.Id, 20, ct);

        return new ChatResponse
        {
            ConversationId = conversation.Id,
            Reply    = reply,
            Language = replyLang,
            History  = history.Select(m => new ChatMessageDto
            {
                Id       = m.Id,
                Role     = m.Role.ToString(),
                Content  = m.Content,
                Language = m.DetectedLanguage,
                SentAt   = m.SentAt
            }).ToList()
        };
    }

    // ── Public: GetHistory ───────────────────────────────────────────────────
    public async Task<IEnumerable<ChatMessageDto>> GetHistoryAsync(
        int conversationId, CancellationToken ct = default)
    {
        var msgs = await _chatRepository.GetRecentMessagesAsync(conversationId, 50, ct);
        return msgs.Select(m => new ChatMessageDto
        {
            Id       = m.Id,
            Role     = m.Role.ToString(),
            Content  = m.Content,
            Language = m.DetectedLanguage,
            SentAt   = m.SentAt
        });
    }

    // ── Normalisation helpers ────────────────────────────────────────────────
    private static readonly Dictionary<char, char> CM = new()
    {
        ['ə']='e',['ö']='o',['ü']='u',['ğ']='g',
        ['ı']='i',['ş']='s',['ç']='c',['ё']='е'
    };

    private static string N(string text)
    {
        text = text.ToLowerInvariant().Trim();
        var sb = new StringBuilder(text.Length);
        foreach (var c in text)
            sb.Append(CM.TryGetValue(c, out var m) ? m : c);
        return System.Text.RegularExpressions.Regex
            .Replace(sb.ToString(), @"[^a-z0-9а-я\s]", " ");
    }

    private static bool Has(string norm, params string[] kw)
    {
        foreach (var k in kw)
        {
            if (norm.Contains(k, StringComparison.OrdinalIgnoreCase)) return true;
            foreach (var w in norm.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                if (w.Length >= 4 && k.Length >= 4 &&
                    Math.Abs(w.Length - k.Length) <= 2 &&
                    Lev(w, k) <= 2) return true;
        }
        return false;
    }

    private static int Lev(string a, string b)
    {
        var d = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) d[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1; j <= b.Length; j++)
            {
                int cost = a[i-1] == b[j-1] ? 0 : 1;
                d[i,j] = Math.Min(Math.Min(d[i-1,j]+1, d[i,j-1]+1), d[i-1,j-1]+cost);
            }
        return d[a.Length, b.Length];
    }

    // ── Language detection ───────────────────────────────────────────────────
    private static string DetectLanguage(string text, string? preferred)
    {
        if (text.Any(c => c is >= '\u0600' and <= '\u06FF')) return "ar";
        if (text.Any(c => c is >= '\u4E00' and <= '\u9FFF')) return "zh";
        if (text.Any(c => c is >= '\u3040' and <= '\u30FF')) return "ja";
        if (text.Any(c => c is >= '\uAC00' and <= '\uD7A3')) return "ko";
        if (text.Any(c => c is >= '\u0400' and <= '\u04FF')) return "ru";
        var n = N(text);
        if (Has(n,"ucus","bilet","rezervasiya","baqaj","oturacaq","salam",
                  "qeydiyyat","sifre","legv","xidmet")) return "az";
        if (Has(n,"ucak","koltuk","merhaba","tesekur","lutfen","kayit","iptal")) return "tr";
        if (Has(n,"flug","buchung","gepack","sitz","zahlung","hallo","danke","bitte")) return "de";
        if (Has(n,"vol","reservation","bagage","siege","paiement","bonjour","merci")) return "fr";
        if (Has(n,"vuelo","reserva","equipaje","asiento","pago","hola","gracias")) return "es";
        if (Has(n,"volo","prenotazione","bagaglio","posto","pagamento","ciao","grazie")) return "it";
        if (Has(n,"voo","bagagem","assento","pagamento","obrigado","bilhete")) return "pt";
        if (Has(n,"lot","rezerwacja","bagaz","miejsce","dziekuje")) return "pl";
        if (Has(n,"vlucht","boeking","stoel","betaling","bedankt")) return "nl";
        if (!string.IsNullOrWhiteSpace(preferred) && preferred.Length is 2 or 3)
            return preferred.ToLowerInvariant();
        return "en";
    }

    // ── Language-switch commands ─────────────────────────────────────────────
    private static string? TryLangSwitch(string n) =>
        Has(n,"speak english","in english","ingilisc","po anglijski","auf englisch") ? "en" :
        Has(n,"azerbaijani","azerbaycan","azeri","azerbaycanca") ? "az" :
        Has(n,"russian","po russki","na russkom","rusca","govori po russki") ? "ru" :
        Has(n,"turkish","turkce","turkisch","in turkish") ? "tr" :
        Has(n,"german","deutsch","auf deutsch","almanca") ? "de" :
        Has(n,"french","francais","fransizca") ? "fr" :
        Has(n,"spanish","espanol","ispanyolca") ? "es" :
        Has(n,"italian","italiano","italyanca") ? "it" :
        Has(n,"arabic","in arabic") ? "ar" :
        Has(n,"chinese","mandarin","in chinese") ? "zh" :
        Has(n,"japanese","in japanese") ? "ja" :
        Has(n,"portuguese","portugues","in portuguese") ? "pt" :
        Has(n,"polish","polski","in polish") ? "pl" :
        Has(n,"dutch","nederlands","in dutch") ? "nl" :
        Has(n,"korean","in korean") ? "ko" :
        null;

    private static string LangSwitchAck(string l) => l switch
    {
        "az" => "Əlbəttə! Bundan sonra Azərbaycan dilində danışacağam. ✈️ Sizə necə kömək edə bilərəm?",
        "ru" => "Конечно! Продолжу по-русски. ✈️ Чем могу помочь?",
        "tr" => "Tabii! Türkçe devam ediyorum. ✈️ Size nasıl yardımcı olabilirim?",
        "de" => "Natürlich! Weiter auf Deutsch. ✈️ Wie kann ich Ihnen helfen?",
        "fr" => "Bien sûr! Je continue en français. ✈️ Comment puis-je vous aider?",
        "es" => "¡Por supuesto! Continuamos en español. ✈️",
        "it" => "Certo! Continuerò in italiano. ✈️",
        "ar" => "بالطبع! سأواصل بالعربية. ✈️",
        "zh" => "当然！我会用中文继续。✈️",
        "ja" => "もちろん！日本語でお答えします。✈️",
        "pt" => "Claro! Continuarei em português. ✈️",
        "pl" => "Oczywiście! Kontynuuję po polsku. ✈️",
        "nl" => "Natuurlijk! Ik ga verder in het Nederlands. ✈️",
        "ko" => "물론입니다! 한국어로 답변합니다. ✈️",
        _ => "Of course! Continuing in English. ✈️ How can I assist you?"
    };

    // ── Intent classification ────────────────────────────────────────────────
    private static readonly Dictionary<string, string[]> Intents = new()
    {
        ["greeting"]   = ["hello","hi","hey","howdy","salam","slam","slm","sa",
                          "sabah","merhaba","selam","privet","ciao","hola","bonjour","ola"],
        ["thanks"]     = ["thanks","thank","thx","tnx","ty","tesekkur","sagol",
                          "merci","danke","gracias","spasibo","obrigado","grazie"],
        ["booking"]    = ["book","booking","reserve","reservation","ticket","buy ticket",
                          "bilet","bilet al","rezerv","rezervasiya","bron","bron et",
                          "bilet almaq","bronirovanje"],
        ["baggage"]    = ["baggage","luggage","bag","bags","carryon","carry on","checked bag",
                          "baqaj","bagaj","bajag","el yuku","yuk","bagaz",
                          "lugage","lugagee","baggge","bagge"],
        ["seat"]       = ["seat","chair","window seat","aisle seat","seat selection","seating",
                          "oturacaq","oturacag","oturacaq secimi","oturacag secimi",
                          "yer secimi","yer","kreslo","kresl","koltuk",
                          "vybor mesta","place","location"],
        ["checkin"]    = ["checkin","check in","check-in","boarding pass","online checkin",
                          "boarding","qeydiyyat","registraciya","online qeydiyyat"],
        ["meal"]       = ["meal","food","eat","lunch","dinner","breakfast","snack",
                          "vegetarian","vegan","halal","kosher",
                          "yemek","xorek","xorak","yemek secimi","pitanie"],
        ["payment"]    = ["payment","pay","price","cost","how much","fare",
                          "visa","mastercard","credit card","debit card",
                          "odenis","qiymet","pul","oplata","cena"],
        ["flight"]     = ["flight","flights","departure","arrival","schedule","route",
                          "destination","travel","flying",
                          "ucus","reys","vylety","рейс","flug","vol","vuelo"],
        ["cancel"]     = ["cancel","cancellation","void","annul","undo booking",
                          "legv","legv et","отмена","stornieren","annuler","cancelar"],
        ["refund"]     = ["refund","money back","reimbursement",
                          "geri odeme","возврат","ruckerstattung","remboursement"],
        ["assistance"] = ["assist","wheelchair","disability","medical","special needs",
                          "unaccompanied","pregnant","xususi yardim","инвалид","rollstuhl"],
        ["login"]      = ["login","signin","sign in","giris","hesaba gir","войти","вход",
                          "participant code","member code","istirakci kodu","ep-"],
        ["register"]   = ["register","signup","sign up","create account",
                          "qeydiyyat et","регистрация","hesab yarat","new account"],
        ["password"]   = ["password","forgot password","forgot account","forgot my account",
                          "reset password","sifre","parol","пароль","hesabimi unutdum",
                          "sifre sifirla","hesab unudum"],
        ["status"]     = ["status","flight status","delayed","on time","track flight",
                          "ucusun statusu","статус рейса","verspatet","en retard"],
        ["contact"]    = ["contact","support","help","customer service","live agent","human",
                          "elaqe","destek","yardim","поддержка","kontakt"],
        ["offtopic"]   = ["weather","bitcoin","crypto","football","soccer","movie","music",
                          "history","politics","recipe","hava","погода","news","joke"]
    };

    private static string ClassifyIntent(string n)
    {
        foreach (var kvp in Intents)
            if (Has(n, kvp.Value)) return kvp.Key;
        return "unknown";
    }

    // ── Reply dispatcher ─────────────────────────────────────────────────────
    private static (string reply, string lang) GenerateReply(string message, string lang)
    {
        var n = N(message);
        var sw = TryLangSwitch(n);
        if (sw is not null) return (LangSwitchAck(sw), sw);
        return ClassifyIntent(n) switch
        {
            "greeting"   => (Greeting(lang),   lang),
            "thanks"     => (Thanks(lang),     lang),
            "booking"    => (Booking(lang),    lang),
            "checkin"    => (Checkin(lang),    lang),
            "baggage"    => (Baggage(lang),    lang),
            "seat"       => (Seat(lang),       lang),
            "meal"       => (Meal(lang),       lang),
            "payment"    => (Payment(lang),    lang),
            "flight"     => (Flight(lang),     lang),
            "cancel"     => (Cancel(lang),     lang),
            "refund"     => (Refund(lang),     lang),
            "assistance" => (Assistance(lang), lang),
            "login"      => (Login(lang),      lang),
            "register"   => (Register(lang),   lang),
            "password"   => (Password(lang),   lang),
            "status"     => (Status(lang),     lang),
            "contact"    => (Contact(lang),    lang),
            "offtopic"   => (OffTopic(lang),   lang),
            _            => (Default(lang),    lang)
        };
    }

    // ── Reply templates ──────────────────────────────────────────────────────
    private static string Greeting(string l) => l switch
    {
        "az" => "Salam! Eiphorus Airlines-ə xoş gəlmisiniz. ✈️ Bilet rezervasiyası, oturacaq seçimi, onlayn check-in, baqaj qaydaları və daha çox mövzuda kömək edə bilərəm. Necə kömək edə bilərəm?",
        "ru" => "Привет! Добро пожаловать в Eiphorus Airlines. ✈️ Могу помочь с бронированием, выбором места, регистрацией, багажом и другими вопросами. Чем могу помочь?",
        "tr" => "Merhaba! Eiphorus Airlines'a hoş geldiniz. ✈️ Bilet rezervasyonu, oturma yeri seçimi, check-in ve bagaj konularında yardımcı olabilirim.",
        "de" => "Hallo! Willkommen bei Eiphorus Airlines. ✈️ Ich helfe mit Buchungen, Sitzwahl, Check-in und Gepäck. Wie kann ich Ihnen helfen?",
        "fr" => "Bonjour! Bienvenue chez Eiphorus Airlines. ✈️ Réservations, choix de siège, enregistrement, bagages — je suis là pour vous aider!",
        "es" => "¡Hola! Bienvenido a Eiphorus Airlines. ✈️ Puedo ayudarle con reservas, asiento, check-in y equipaje. ¿En qué puedo ayudarle?",
        "it" => "Ciao! Benvenuto su Eiphorus Airlines. ✈️ Posso aiutarla con prenotazioni, scelta del posto, check-in e bagagli.",
        "ar" => "مرحباً! أهلاً بك في Eiphorus Airlines. ✈️ يمكنني مساعدتك في الحجز واختيار المقعد والتسجيل والأمتعة.",
        "zh" => "您好！欢迎来到 Eiphorus Airlines。✈️ 我可以帮助您预订机票、选座、值机和行李问题。",
        "ja" => "こんにちは！Eiphorus Airlinesへようこそ。✈️ 予約、座席選択、チェックイン、荷物についてお手伝いできます。",
        "pt" => "Olá! Bem-vindo à Eiphorus Airlines. ✈️ Posso ajudá-lo com reservas, seleção de assentos, check-in e bagagem.",
        "pl" => "Cześć! Witamy w Eiphorus Airlines. ✈️ Mogę pomóc z rezerwacją, wyborem miejsca, odprawą i bagażem.",
        "nl" => "Hallo! Welkom bij Eiphorus Airlines. ✈️ Ik kan helpen met boekingen, stoelkeuze, inchecken en bagage.",
        "ko" => "안녕하세요! Eiphorus Airlines에 오신 걸 환영합니다. ✈️ 예약, 좌석 선택, 체크인, 수하물 등을 도와드릴 수 있습니다.",
        _ => "Hello! Welcome to Eiphorus Airlines. ✈️ I can help with flight bookings, seat selection, online check-in, baggage, payments, and more. How can I assist you?"
    };

    private static string Thanks(string l) => l switch
    {
        "az" => "Zəhmət olmasa! Başqa sualınız varsa, həmişə kömək etməyə hazıram. 😊",
        "ru" => "Пожалуйста! Всегда готов помочь с другими вопросами. 😊",
        "tr" => "Rica ederim! Başka bir sorunuz varsa yardımcı olmaktan memnuniyet duyarım. 😊",
        "de" => "Gerne! Für weitere Fragen stehe ich jederzeit zur Verfügung. 😊",
        "fr" => "Avec plaisir! N'hésitez pas si vous avez d'autres questions. 😊",
        "es" => "¡De nada! Estoy aquí para cualquier otra consulta. 😊",
        "ar" => "على الرحب والسعة! أنا هنا لأي استفسار آخر. 😊",
        "zh" => "不客气！如果还有其他问题，请随时告诉我。😊",
        "ja" => "どういたしまして！他にご質問があればいつでもどうぞ。😊",
        "pt" => "De nada! Estou sempre disponível para mais perguntas. 😊",
        "ko" => "천만에요! 다른 질문이 있으시면 언제든지 물어보세요. 😊",
        _ => "You're welcome! Feel free to ask if you have any other questions. 😊"
    };

    private static string Booking(string l) => l switch
    {
        "az" => "Bilet rezervasiyası üçün ana səhifəmizdən uçuş axtarışı edin, tarix, sərnişin sayını və kabin sinifini seçin, sonra ödəniş addımına keçin. Rezervasiya nömrəniz e-poçtunuza göndəriləcək.",
        "ru" => "Для бронирования перейдите на главную страницу, найдите рейс, выберите дату, количество пассажиров и класс обслуживания, затем перейдите к оплате. Номер бронирования придёт на ваш email.",
        "tr" => "Bilet rezervasyonu için ana sayfamızdan uçuş arayın, tarih, yolcu sayısı ve kabin sınıfını seçin, ardından ödeme adımına geçin. Rezervasyon numaranız e-postanıza gönderilecek.",
        "de" => "Um zu buchen, suchen Sie auf unserer Startseite nach einem Flug, wählen Sie Datum, Passagiere und Klasse und gehen Sie dann zur Zahlung. Ihre Buchungsnummer wird per E-Mail gesendet.",
        "fr" => "Pour réserver, cherchez un vol sur notre page d'accueil, sélectionnez la date, les passagers et la classe, puis passez au paiement. Votre référence sera envoyée par email.",
        "es" => "Para reservar, busque un vuelo en nuestra página principal, seleccione fecha, pasajeros y clase, luego proceda al pago. Su referencia de reserva se enviará por email.",
        "ar" => "للحجز، ابحث عن رحلة في صفحتنا الرئيسية، واختر التاريخ وعدد الركاب والدرجة، ثم انتقل إلى الدفع. سيتم إرسال رقم الحجز إلى بريدك الإلكتروني.",
        _ => "To book a flight, search on our homepage, select your date, passenger count, and cabin class, then proceed to checkout. Your booking reference will be sent to your email."
    };

    private static string Checkin(string l) => l switch
    {
        "az" => "Onlayn check-in uçuşdan 24 saat əvvəl başlayır. 'Check-in' bölməsinə keçib rezervasiya nömrənizi daxil edin. Uğurlu check-in-dən sonra boarding kartınızı yükləyə bilərsiniz.",
        "ru" => "Онлайн-регистрация открывается за 24 часа до вылета. Перейдите в раздел 'Регистрация', введите номер бронирования. После успешной регистрации можно скачать посадочный талон.",
        "tr" => "Online check-in uçuştan 24 saat önce başlar. 'Check-in' bölümünden rezervasyon numaranızı girin. Başarılı check-in sonrası biniş kartınızı indirebilirsiniz.",
        "de" => "Der Online-Check-in öffnet 24 Stunden vor dem Abflug. Gehen Sie zum Bereich 'Check-in' und geben Sie Ihre Buchungsnummer ein. Nach dem Check-in können Sie Ihre Bordkarte herunterladen.",
        "fr" => "L'enregistrement en ligne ouvre 24h avant le départ. Rendez-vous dans la section 'Check-in' et entrez votre référence de réservation. Vous pourrez ensuite télécharger votre carte d'embarquement.",
        "es" => "El check-in online abre 24 horas antes de la salida. Vaya a la sección 'Check-in' e ingrese su número de reserva. Luego puede descargar su tarjeta de embarque.",
        "ar" => "يبدأ تسجيل الوصول عبر الإنترنت قبل 24 ساعة من الرحلة. انتقل إلى قسم 'تسجيل الوصول' وأدخل رقم حجزك. يمكنك بعدها تحميل بطاقة الصعود.",
        _ => "Online check-in opens 24 hours before departure. Visit the 'Check-in' section and enter your booking reference. After successful check-in, you can download your boarding pass."
    };

    private static string Baggage(string l) => l switch
    {
        "az" => "Standart bilet: 1 əl yükü (8 kq). Ödənişli seçim: 20 kq çanta rezervasiya zamanı əlavə edilə bilər. Artıq çəki haqqı tutulur. Tam baqaj siyasəti üçün saytımıza baxın.",
        "ru" => "Стандартный билет: 1 ручная кладь (8 кг). Платная опция: 20 кг зарегистрированный багаж можно добавить при бронировании. За сверхнормативный багаж взимается плата.",
        "tr" => "Standart bilet: 1 el bagajı (8 kg). Ücretli seçenek: 20 kg valiz rezervasyon sırasında eklenebilir. Fazla bagaj ücreti uygulanır.",
        "de" => "Standardticket: 1 Handgepäck (8 kg). Gebührenpflichtig: 20 kg Aufgabegepäck kann bei der Buchung hinzugefügt werden. Für Übergepäck fallen Gebühren an.",
        "fr" => "Billet standard: 1 bagage cabine (8 kg). Option payante: 20 kg de bagage enregistré peut être ajouté lors de la réservation. Des frais s'appliquent pour les excédents.",
        "es" => "Billete estándar: 1 equipaje de mano (8 kg). Opción de pago: se puede añadir 20 kg de maleta facturada al reservar. Se cobran cargos por exceso de equipaje.",
        "ar" => "التذكرة القياسية: حقيبة يد واحدة (8 كجم). خيار مدفوع: يمكن إضافة 20 كجم أمتعة مسجلة عند الحجز. تُطبق رسوم على الأمتعة الزائدة.",
        _ => "Standard ticket includes 1 carry-on (8 kg). Paid option: 20 kg checked bag can be added at booking. Fees apply for excess baggage. Check our site for the full baggage policy."
    };

    private static string Seat(string l) => l switch
    {
        "az" => "Oturacaq seçimi rezervasiya prosesinin 'Oturacaq Seçimi' addımında edilir. Pəncərə, koridor və standart oturacaqlar mövcuddur. Hər oturacaq növü üçün görsel xəritə təqdim edilir. Bəzi premium oturacaqlar əlavə ücret tələb edir.",
        "ru" => "Выбор места выполняется на шаге 'Выбор места' при бронировании. Доступны места у окна, у прохода и стандартные. Представлена визуальная карта салона. Некоторые премиальные места требуют доплаты.",
        "tr" => "Oturma yeri seçimi rezervasyon sürecinin 'Oturma Yeri Seçimi' adımında yapılır. Pencere, koridor ve standart oturma yerleri mevcuttur. Görsel uçak planı sunulmaktadır. Bazı premium oturma yerleri ek ücret gerektirebilir.",
        "de" => "Die Sitzplatzwahl erfolgt im Schritt 'Sitzplatzwahl' bei der Buchung. Fenster-, Gang- und Standardplätze stehen zur Verfügung. Ein visueller Sitzplan wird angezeigt. Einige Premium-Plätze kosten extra.",
        "fr" => "La sélection de siège se fait à l'étape 'Choix du siège' lors de la réservation. Les places fenêtre, couloir et standard sont disponibles. Un plan visuel de la cabine est fourni.",
        "es" => "La selección de asiento se realiza en el paso 'Selección de Asiento' al reservar. Hay disponibles asientos de ventana, pasillo y estándar. Se muestra un mapa visual del avión.",
        "ar" => "يتم اختيار المقعد في خطوة 'اختيار المقعد' أثناء الحجز. تتوفر مقاعد بجانب النافذة والممر والمقاعد القياسية. يتم عرض خريطة مرئية لمقاعد الطائرة.",
        _ => "Seat selection is done during the 'Seat Selection' step of booking. Window, aisle, and standard seats are available with a visual seat map. Some premium seats may have an extra fee."
    };

    private static string Meal(string l) => l switch
    {
        "az" => "Uçuş zamanı yemək xidməti mövcuddur. Rezervasiya zamanı standart, vegetarian, vegan, halal, kosher və ya xüsusi pəhriz yeməyi seçə bilərsiniz.",
        "ru" => "Питание на борту доступно. При бронировании можно выбрать стандартное, вегетарианское, веганское, халяльное, кошерное или диетическое меню.",
        "tr" => "Uçuş sırasında yemek hizmeti mevcuttur. Rezervasyon sırasında standart, vejetaryen, vegan, helal, koşer veya özel diyet yemeği seçebilirsiniz.",
        "de" => "Bordverpflegung ist verfügbar. Bei der Buchung können Sie Standard-, vegetarische, vegane, Halal-, Koscher- oder Spezialdiätmahlzeiten wählen.",
        "fr" => "Le service de restauration est disponible à bord. Lors de la réservation, vous pouvez choisir un repas standard, végétarien, végétalien, halal, casher ou diététique.",
        "ar" => "تتوفر خدمة الوجبات على متن الطائرة. يمكنك اختيار وجبة قياسية أو نباتية أو حلال أو كوشير أو نظام غذائي خاص عند الحجز.",
        _ => "In-flight meal service is available. During booking, you can select standard, vegetarian, vegan, halal, kosher, or special dietary meals."
    };

    private static string Payment(string l) => l switch
    {
        "az" => "Visa və MasterCard qəbul edilir. Bütün əməliyyatlar SSL şifrələməsi ilə qorunur. Ödəniş uğurlu olduqdan sonra rezervasiya nömrəniz e-poçtunuza göndəriləcək.",
        "ru" => "Принимаются Visa и MasterCard. Все транзакции защищены SSL-шифрованием. После успешной оплаты номер бронирования придёт на email.",
        "tr" => "Visa ve MasterCard kabul edilmektedir. Tüm işlemler SSL şifreleme ile korunmaktadır. Ödeme başarılı olduğunda rezervasyon numaranız e-postanıza gönderilecek.",
        "de" => "Visa und MasterCard werden akzeptiert. Alle Transaktionen sind SSL-verschlüsselt. Nach erfolgreicher Zahlung erhalten Sie Ihre Buchungsnummer per E-Mail.",
        "fr" => "Visa et MasterCard sont acceptés. Toutes les transactions sont protégées par SSL. Après le paiement réussi, votre référence sera envoyée par email.",
        "es" => "Se aceptan Visa y MasterCard. Todas las transacciones están protegidas con SSL. Tras el pago exitoso, recibirá su referencia de reserva por email.",
        "ar" => "يتم قبول Visa وMasterCard. جميع المعاملات محمية بتشفير SSL. بعد الدفع الناجح، سيتم إرسال رقم الحجز إلى بريدك الإلكتروني.",
        _ => "We accept Visa and MasterCard. All transactions are SSL-encrypted. After successful payment, your booking reference will be emailed to you."
    };

    private static string Flight(string l) => l switch
    {
        "az" => "Uçuş axtarmaq üçün ana səhifəmizdəki axtarış formasından istifadə edin. Mövcud marşrutlar: Bakı, İstanbul, London, Dubai, Paris, Nyu-York, Tokyo. Tarix, kabin sinifi və sərnişin sayını daxil edin.",
        "ru" => "Для поиска рейсов воспользуйтесь формой поиска на главной странице. Доступные маршруты: Баку, Стамбул, Лондон, Дубай, Париж, Нью-Йорк, Токио. Укажите дату, класс и количество пассажиров.",
        "tr" => "Uçuş aramak için ana sayfamızdaki arama formunu kullanın. Mevcut güzergahlar: Bakü, İstanbul, Londra, Dubai, Paris, New York, Tokyo. Tarih, kabin sınıfı ve yolcu sayısını girin.",
        "de" => "Suchen Sie auf unserer Startseite nach Flügen. Verfügbare Strecken: Baku, Istanbul, London, Dubai, Paris, New York, Tokio. Geben Sie Datum, Klasse und Passagieranzahl ein.",
        "fr" => "Utilisez le formulaire de recherche sur notre page d'accueil. Destinations disponibles: Bakou, Istanbul, Londres, Dubaï, Paris, New York, Tokyo. Indiquez la date, la classe et le nombre de passagers.",
        "es" => "Use el formulario de búsqueda en nuestra página principal. Rutas disponibles: Bakú, Estambul, Londres, Dubái, París, Nueva York, Tokio. Introduzca fecha, clase y número de pasajeros.",
        "ar" => "استخدم نموذج البحث في صفحتنا الرئيسية. الوجهات المتاحة: باكو، إسطنبول، لندن، دبي، باريس، نيويورك، طوكيو.",
        _ => "Use the search form on our homepage to find flights. Available routes include Baku, Istanbul, London, Dubai, Paris, New York, and Tokyo. Enter your date, cabin class, and passenger count."
    };

    private static string Cancel(string l) => l switch
    {
        "az" => "Rezervasiyanı ləğv etmək üçün hesabınıza girin və 'Rezervasiyalarım' bölməsinə keçin. Ləğv şərtləri seçilmiş tarife görə dəyişir. Bəzi tariflər geri öndəməyə icazə vermir.",
        "ru" => "Для отмены войдите в аккаунт и перейдите в раздел 'Мои бронирования'. Условия отмены зависят от выбранного тарифа. Некоторые тарифы не подлежат возврату.",
        "tr" => "İptal etmek için hesabınıza giriş yapın ve 'Rezervasyonlarım' bölümüne gidin. İptal koşulları seçilen tarifeye göre değişir.",
        "de" => "Zum Stornieren melden Sie sich an und gehen Sie zu 'Meine Buchungen'. Die Stornierungsbedingungen hängen vom gewählten Tarif ab.",
        "fr" => "Pour annuler, connectez-vous et allez dans 'Mes réservations'. Les conditions d'annulation varient selon le tarif choisi.",
        "es" => "Para cancelar, inicie sesión y vaya a 'Mis Reservas'. Las condiciones de cancelación varían según la tarifa elegida.",
        "ar" => "للإلغاء، سجّل الدخول وانتقل إلى 'حجوزاتي'. تختلف شروط الإلغاء حسب التعرفة المختارة.",
        _ => "To cancel, log in and go to 'My Bookings'. Cancellation terms vary by ticket type. Some fares may be non-refundable."
    };

    private static string Refund(string l) => l switch
    {
        "az" => "Geri ödəmə üçün biletinizin şərtlərini yoxlayın. Uyğun tariflərdə geri ödəmə 5-10 iş günü ərzində kartınıza qayıdır.",
        "ru" => "Для возврата проверьте условия вашего билета. При подходящем тарифе средства возвращаются на карту в течение 5–10 рабочих дней.",
        "tr" => "Para iadesi için biletinizin koşullarını kontrol edin. Uygun tarifelerde iade 5-10 iş günü içinde kartınıza yansır.",
        "de" => "Überprüfen Sie die Bedingungen Ihres Tickets. Bei erstattungsfähigen Tarifen erfolgt die Rückerstattung innerhalb von 5–10 Werktagen.",
        "fr" => "Vérifiez les conditions de votre billet. Pour les tarifs remboursables, le remboursement prend 5 à 10 jours ouvrables.",
        "es" => "Verifique las condiciones de su billete. Para tarifas reembolsables, el reembolso tarda 5-10 días hábiles.",
        "ar" => "تحقق من شروط تذكرتك. في حالة التعرفات القابلة للاسترداد، يُعاد المبلغ خلال 5–10 أيام عمل.",
        _ => "Check your ticket's refund conditions. For eligible fares, refunds are processed within 5–10 business days to your original payment method."
    };

    private static string Assistance(string l) => l switch
    {
        "az" => "Xüsusi yardım (əlil arabasının, tibbi dəstəyin, müşayiətsiz uşaqların) üçün rezervasiya zamanı 'Xüsusi Yardım' bölməsini seçin və ya bizimlə əlaqə saxlayın.",
        "ru" => "Для особой помощи (инвалидная коляска, медицинская поддержка, несопровождаемые дети) выберите 'Специальная помощь' при бронировании или свяжитесь с нами.",
        "tr" => "Özel yardım (tekerlekli sandalye, tıbbi destek, refakatsiz çocuklar) için rezervasyon sırasında 'Özel Yardım' seçeneğini seçin veya bizimle iletişime geçin.",
        "de" => "Für Sonderhilfe (Rollstuhl, medizinische Unterstützung, unbegleitete Kinder) wählen Sie bei der Buchung 'Besondere Hilfe' oder kontaktieren Sie uns.",
        "fr" => "Pour une assistance spéciale (fauteuil roulant, aide médicale, mineurs non accompagnés), sélectionnez 'Assistance spéciale' lors de la réservation ou contactez-nous.",
        "es" => "Para asistencia especial (silla de ruedas, apoyo médico, menores no acompañados), seleccione 'Asistencia especial' al reservar o contáctenos.",
        "ar" => "للحصول على مساعدة خاصة (كرسي متحرك، دعم طبي، أطفال غير مصحوبين)، اختر 'المساعدة الخاصة' عند الحجز أو تواصل معنا.",
        _ => "For special assistance (wheelchair, medical support, unaccompanied minors), select 'Special Assistance' during booking or contact our support team."
    };

    private static string Login(string l) => l switch
    {
        "az" => "Giriş üçün İştirakçı Kodunuzu (EP-XXXXXX formatında) və şifrənizi daxil edin. Kodunuzu unutmuşsunuzsa, qeydiyyat zamanı göstərilən kodu yoxlayın.",
        "ru" => "Для входа введите ваш Код участника (формат EP-XXXXXX) и пароль. Если вы забыли код, проверьте письмо, которое было отправлено при регистрации.",
        "tr" => "Giriş yapmak için Katılımcı Kodunuzu (EP-XXXXXX formatında) ve şifrenizi girin. Kodu unuttuysanız, kayıt sırasında gönderilen e-postayı kontrol edin.",
        "de" => "Zum Einloggen geben Sie Ihren Teilnehmercode (Format EP-XXXXXX) und Ihr Passwort ein. Haben Sie den Code vergessen, prüfen Sie die bei der Registrierung gesendete E-Mail.",
        "fr" => "Pour vous connecter, saisissez votre Code Participant (format EP-XXXXXX) et votre mot de passe. Si vous avez oublié le code, vérifiez l'email envoyé lors de l'inscription.",
        "es" => "Para iniciar sesión, ingrese su Código de Participante (formato EP-XXXXXX) y contraseña. Si olvidó el código, revise el email enviado al registrarse.",
        "ar" => "لتسجيل الدخول، أدخل كود المشارك (بتنسيق EP-XXXXXX) وكلمة المرور. إذا نسيت الكود، تحقق من البريد الإلكتروني المُرسَل عند التسجيل.",
        _ => "To log in, enter your Participant Code (format EP-XXXXXX) and password. If you've forgotten your code, check the email sent during registration."
    };

    private static string Register(string l) => l switch
    {
        "az" => "Qeydiyyat üçün 'Qeydiyyat' səhifəsinə keçin, şəxsi məlumatlarınızı, sənəd məlumatlarınızı, e-poçt ünvanınızı və şifrənizi daxil edin. Uğurlu qeydiyyatdan sonra unikal İştirakçı Kodunuz yaradılacaq.",
        "ru" => "Для регистрации перейдите на страницу 'Регистрация', введите личные данные, реквизиты документа, email и пароль. После успешной регистрации будет создан уникальный Код участника.",
        "tr" => "Kayıt olmak için 'Kayıt' sayfasına gidin, kişisel bilgilerinizi, belge bilgilerinizi, e-postanızı ve şifrenizi girin. Başarılı kayıt sonrası benzersiz Katılımcı Kodunuz oluşturulacak.",
        "de" => "Zur Registrierung gehen Sie auf die Seite 'Registrierung' und geben Sie persönliche Daten, Dokumentinformationen, E-Mail und Passwort ein. Nach der Registrierung erhalten Sie einen Teilnehmercode.",
        "fr" => "Pour vous inscrire, allez sur la page 'Inscription' et renseignez vos données personnelles, informations de document, email et mot de passe. Vous recevrez un Code Participant unique.",
        "es" => "Para registrarse, vaya a la página 'Registro' e ingrese sus datos personales, información del documento, email y contraseña. Recibirá un Código de Participante único.",
        "ar" => "للتسجيل، انتقل إلى صفحة 'التسجيل' وأدخل بياناتك الشخصية ومعلومات المستند والبريد الإلكتروني وكلمة المرور. ستحصل على كود مشارك فريد بعد التسجيل.",
        _ => "To register, go to the 'Register' page, enter your personal info, document details, email, and password. After successful registration, your unique Participant Code will be created."
    };

    private static string Password(string l) => l switch
    {
        "az" => "Şifrəni unutmusunuzsa, 'Giriş' səhifəsindəki 'Hesabımı unutmuşam' linkindən istifadə edin. E-poçtunuzu daxil edin — sıfırlama linki göndəriləcək.",
        "ru" => "Если вы забыли пароль, нажмите ссылку 'Забыл данные аккаунта' на странице входа. Введите свой email — ссылка для сброса пароля будет отправлена.",
        "tr" => "Şifrenizi unuttuysanız, giriş sayfasındaki 'Hesabımı unuttum' linkini kullanın. E-postanızı girin — sıfırlama linki gönderilecek.",
        "de" => "Wenn Sie Ihr Passwort vergessen haben, klicken Sie auf der Login-Seite auf 'Konto-Daten vergessen'. Geben Sie Ihre E-Mail ein — ein Reset-Link wird gesendet.",
        "fr" => "Si vous avez oublié votre mot de passe, utilisez le lien 'J'ai oublié mon compte' sur la page de connexion. Entrez votre email — un lien de réinitialisation sera envoyé.",
        "es" => "Si olvidó su contraseña, use el enlace 'Olvidé mi cuenta' en la página de inicio de sesión. Ingrese su email — se enviará un enlace de restablecimiento.",
        "ar" => "إذا نسيت كلمة المرور، استخدم رابط 'نسيت حسابي' في صفحة تسجيل الدخول. أدخل بريدك الإلكتروني وسيتم إرسال رابط إعادة التعيين.",
        _ => "If you've forgotten your password, use the 'Forgot my account' link on the login page. Enter your email — a password reset link will be sent to you."
    };

    private static string Status(string l) => l switch
    {
        "az" => "Uçuş statusunu yoxlamaq üçün rezervasiya nömrəniz ilə 'Check-in' bölməsinə daxil olun. Real vaxt məlumatı orada əlçatandır.",
        "ru" => "Для проверки статуса рейса войдите в раздел 'Регистрация' с номером бронирования. Информация в режиме реального времени доступна там.",
        "tr" => "Uçuş durumunu kontrol etmek için rezervasyon numaranızla 'Check-in' bölümüne girin. Gerçek zamanlı bilgi orada mevcuttur.",
        "de" => "Zum Überprüfen des Flugstatus gehen Sie mit Ihrer Buchungsnummer zum Bereich 'Check-in'. Echtzeitinformationen sind dort verfügbar.",
        "fr" => "Pour vérifier le statut du vol, connectez-vous à la section 'Check-in' avec votre référence de réservation. Les informations en temps réel y sont disponibles.",
        "ar" => "للتحقق من حالة الرحلة، ادخل إلى قسم 'تسجيل الوصول' برقم حجزك. المعلومات في الوقت الفعلي متاحة هناك.",
        _ => "To check your flight status, visit the 'Check-in' section with your booking reference. Real-time flight information is available there."
    };

    private static string Contact(string l) => l switch
    {
        "az" => "Bizimlə əlaqə saxlamaq üçün saytımızdakı 'Əlaqə' formasından istifadə edin. 7/24 onlayn dəstək xidmətimiz də mövcuddur.",
        "ru" => "Для связи с нами воспользуйтесь формой 'Контакты' на нашем сайте. Круглосуточная онлайн-поддержка также доступна.",
        "tr" => "Bize ulaşmak için sitemizdeki 'İletişim' formunu kullanın. 7/24 online destek hizmetimiz de mevcuttur.",
        "de" => "Nutzen Sie das Kontaktformular auf unserer Website. Unser 24/7 Online-Support steht ebenfalls zur Verfügung.",
        "fr" => "Utilisez le formulaire 'Contact' sur notre site. Notre support en ligne 24h/24 est également disponible.",
        "es" => "Use el formulario de 'Contacto' en nuestro sitio. También disponemos de soporte en línea 24/7.",
        "ar" => "استخدم نموذج 'التواصل' على موقعنا. كما يتوفر دعم إلكتروني على مدار الساعة.",
        _ => "Use the 'Contact' form on our website to reach us. Our 24/7 online support is also available."
    };

    private static string OffTopic(string l) => l switch
    {
        "az" => "Bağışlayın, bu mövzuda kömək edə bilmirəm. Mən yalnız Eiphorus Airlines xidmətləri haqqında — uçuş, bilet, baqaj, check-in, oturacaq seçimi, hesab və ödəniş mövzularında — məlumat verirəm.",
        "ru" => "Извините, по этой теме помочь не могу. Я отвечаю только на вопросы об услугах Eiphorus Airlines: рейсы, билеты, багаж, регистрация, места, аккаунт и оплата.",
        "tr" => "Üzgünüm, bu konuda yardımcı olamıyorum. Yalnızca Eiphorus Airlines hizmetleri hakkında bilgi veriyorum: uçuş, bilet, bagaj, check-in, oturma yeri, hesap ve ödeme.",
        "de" => "Entschuldigung, dazu kann ich nicht helfen. Ich beantworte nur Fragen zu Eiphorus Airlines-Diensten: Flüge, Tickets, Gepäck, Check-in, Sitzplätze, Konto und Zahlung.",
        "fr" => "Désolé, je ne peux pas aider sur ce sujet. Je réponds uniquement aux questions sur les services Eiphorus Airlines: vols, billets, bagages, enregistrement, sièges, compte et paiement.",
        "es" => "Lo siento, no puedo ayudar con ese tema. Solo respondo preguntas sobre los servicios de Eiphorus Airlines: vuelos, billetes, equipaje, check-in, asientos, cuenta y pago.",
        "ar" => "آسف، لا أستطيع المساعدة في هذا الموضوع. أجيب فقط على أسئلة تتعلق بخدمات Eiphorus Airlines.",
        _ => "I'm sorry, I can only assist with Eiphorus Airlines topics: flights, bookings, baggage, check-in, seat selection, account management, and payments."
    };

    private static string Default(string l) => l switch
    {
        "az" => "Sualınızı daha aydın ifadə edə bilərsinizmi? Uçuş, bilet, baqaj, check-in, oturacaq seçimi, hesab, şifrə və ya ödəniş haqqında kömək edə bilərəm.",
        "ru" => "Не могли бы вы уточнить вопрос? Я могу помочь с рейсами, билетами, багажом, регистрацией, выбором мест, аккаунтом, паролем и оплатой.",
        "tr" => "Sorunuzu biraz daha netleştirebilir misiniz? Uçuşlar, biletler, bagaj, check-in, oturma yeri, hesap, şifre veya ödeme konularında yardımcı olabilirim.",
        "de" => "Könnten Sie Ihre Frage präzisieren? Ich helfe mit Flügen, Tickets, Gepäck, Check-in, Sitzplätzen, Konto, Passwort und Zahlung.",
        "fr" => "Pourriez-vous préciser votre question? Je peux aider avec les vols, billets, bagages, enregistrement, sièges, compte, mot de passe et paiement.",
        "es" => "¿Podría aclarar su pregunta? Puedo ayudar con vuelos, billetes, equipaje, check-in, asientos, cuenta, contraseña o pago.",
        "ar" => "هل يمكنك توضيح سؤالك؟ يمكنني المساعدة في الرحلات والتذاكر والأمتعة وتسجيل الوصول والمقاعد والحساب وكلمة المرور والدفع.",
        _ => "Could you clarify your question? I can help with flights, bookings, baggage, check-in, seat selection, account management, password recovery, or payments."
    };
}
