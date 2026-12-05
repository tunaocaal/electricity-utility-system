namespace Kcetas.WorkOrders.Domain;

// İş emri tipi.
public enum WorkOrderType
{
    MeterInstallation,  // sayaç bağlama
    MeterReplacement,   // sayaç değişimi
    MeterRemoval,       // sayaç sökme
    Disconnection,      // borçtan kesme (5.3)
    Reconnection,       // ödeme sonrası açma (5.3)
    FinalReading        // fesih sonrası son okuma (ABN-06); tamamlanınca kapanış faturası
}

// Durum makinesi (gereksinim 3.1):
//   Open --(ata)--> Assigned --(sahaya çıktı)--> InProgress --(sonuç)--> Completed
//                                                          \--(olmadı)--> Failed
//   Open / Assigned --(iptal)--> Cancelled
public enum WorkOrderStatus
{
    Open,
    Assigned,
    InProgress,
    Completed,
    Failed,
    Cancelled
}

public enum WorkOrderPriority
{
    Low,
    Normal,
    High,
    Urgent
}

// Değişim / sökme nedeni (gereksinim 5.2.2).
public enum WorkOrderReason
{
    Fault,                // arıza
    PeriodicReplacement,  // periyodik değişim (muayene süresi doldu)
    CapacityChange,       // güç/kapasite değişimi
    Objection,            // tüketici itirazı
    SealProblem,          // mühür problemi
    MeterTypeChange,      // sayaç tipi değişimi (örn. akıllı sayaca geçiş)
    Termination,          // sözleşme feshi / kullanım yeri kapanıyor
    Other
}
