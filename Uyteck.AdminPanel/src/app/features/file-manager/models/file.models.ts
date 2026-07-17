export interface FileInfoDto {
    fileName:    string;
    url:         string;
    folder:      string;
    sizeBytes:   number;
    contentType: string;
    uploadedAt:  string;
    sizeFormatted: string;
}

export interface FileUploadResult {
    success: boolean;
    error:   string | null;
    file:    FileInfoDto | null;
}
