export interface SendWhatsAppDto {
    phoneNumber: string;
    message:     string;
}

export interface SendBulkWhatsAppDto {
    phoneNumbers: string[];
    message:      string;
}

export interface WhatsAppSendResult {
    success:     boolean;
    phoneNumber: string;
    messageId:   string | null;
    error:       string | null;
}

export interface WhatsAppStatusDto {
    stateInstance: string;
    isConnected:   boolean;
}
