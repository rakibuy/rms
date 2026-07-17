export type MenuType = 'PARENT' | 'CHILD' | 'EXTERNAL';

export interface MenuCategoryDto {
    id: number;
    name: string;
    description?: string;
    icon?: string;
    displayOrder: number;
    isActive: boolean;
    menuCount: number;
    createdAt?: string;
    updatedAt?: string;
}

export interface CreateMenuCategoryDto {
    name: string;
    description?: string;
    icon?: string;
    displayOrder?: number;
}

export interface UpdateMenuCategoryDto {
    name: string;
    description?: string;
    icon?: string;
    displayOrder?: number;
    isActive?: boolean;
}

export interface MenuDto {
    id: number;
    title: string;
    url: string;
    icon: string;
    menuType: MenuType;
    parentMenuId: number | null;
    level: number;
    displayOrder: number;
    isActive: boolean;
    isSystem: boolean;
    categoryId?: number | null;
    categoryName?: string | null;
    createdAt: string;
    updatedAt: string;
    subMenus?: MenuDto[];
}

export interface CreateMenuDto {
    title: string;
    url: string;
    icon: string;
    menuType: MenuType;
    parentMenuId?: number | null;
    categoryId?: number | null;
    displayOrder?: number;
}

export interface UpdateMenuDto {
    title: string;
    url: string;
    icon: string;
    menuType: MenuType;
    parentMenuId?: number | null;
    categoryId?: number | null;
    displayOrder?: number;
    isActive?: boolean;
}
