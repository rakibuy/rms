export interface EmailTemplateDto {
    name:         string;
    displayName:  string;
    description:  string;
    subject:      string;
    body:         string;
    isCustomized: boolean;
    updatedAt:    string | null;
}

export interface UpsertEmailTemplateDto {
    name:    string;
    subject: string;
    body:    string;
}

export interface SendTestEmailDto {
    templateName: string;
    toEmail:      string;
}
