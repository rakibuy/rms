/**
 * UyteckTable — shared models
 * Import these interfaces when configuring the <uyteck-table> component.
 */

/** Column type determines how cell values are rendered */
export type UyteckColumnType = 'text' | 'number' | 'date' | 'currency' | 'badge' | 'boolean' | 'actions';

/** Single column definition */
export interface UyteckColumn {
    /** Data field key on the row object */
    field: string;
    /** Column header label */
    header: string;
    /** Allow sorting on this column */
    sortable?: boolean;
    /** Allow filtering on this column */
    filterable?: boolean;
    /** Fixed column width (e.g. "120px") */
    width?: string;
    /** Minimum column width */
    minWidth?: string;
    /** Column render type */
    type?: UyteckColumnType;
    /** Date pipe format string — used when type='date' */
    dateFormat?: string;
    /** Currency code — used when type='currency' */
    currencyCode?: string;
    /** Returns a PrimeNG severity class for type='badge' cells */
    badgeSeverity?: (value: any, row: any) => 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';
    /** Transforms the raw cell value to a display string */
    formatter?: (value: any, row: any) => string;
    /** Text alignment in cell */
    align?: 'left' | 'center' | 'right';
    /** Hide column on small screens */
    hideOnMobile?: boolean;
}

/** Table-level configuration */
export interface UyteckTableConfig {
    /** Table title shown in the toolbar */
    title?: string;
    /** Enable pagination */
    paginator?: boolean;
    /** Rows per page (default: 10) */
    rows?: number;
    /** Rows-per-page options */
    rowsPerPageOptions?: number[];
    /** Server-side pagination / sorting */
    lazy?: boolean;
    /** Total records count for lazy mode */
    totalRecords?: number;
    /** Default sort field */
    sortField?: string;
    /** Default sort order: 1 = asc, -1 = desc */
    sortOrder?: number;
    /** Show global search input */
    globalFilter?: boolean;
    /** Fields included in global search */
    globalFilterFields?: string[];
    /** Row selection mode */
    selectionMode?: 'single' | 'multiple' | null;
    /** Show zebra-striped rows */
    striped?: boolean;
    /** Show cell gridlines */
    showGridlines?: boolean;
    /** Table density */
    size?: 'small' | 'large';
    /** Show CSV export button */
    exportable?: boolean;
    /** Show "Add" button in toolbar */
    addButton?: boolean;
    /** Label for the Add button */
    addButtonLabel?: string;
    /** Show edit action in row */
    showEditAction?: boolean;
    /** Show delete action in row */
    showDeleteAction?: boolean;
}
