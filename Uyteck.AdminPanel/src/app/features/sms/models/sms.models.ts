export interface SendSmsDto {
    phoneNumber: string;
    message:     string;
}

export interface SendBulkSmsDto {
    phoneNumbers: string[];
    message:      string;
}

export interface SmsSendResult {
    success:     boolean;
    phoneNumber: string;
    messageId:   string | null;
    error:       string | null;
}

export interface SmsStatusDto {
    provider:     string;
    isConfigured: boolean;
    status:       string;
}
