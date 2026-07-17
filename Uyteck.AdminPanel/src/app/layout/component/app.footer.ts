import { Component } from '@angular/core';

@Component({
    standalone: true,
    selector: 'app-footer',
    template: `
        <div class="layout-footer">
            <span>© 2026 <strong class="text-primary">UYTech Ltd.</strong> All rights reserved. Developed by</span>
            <a href="https://uytechltd.com" target="_blank" rel="noopener noreferrer" class="text-primary font-bold hover:underline">uytechltd.com</a>
        </div>
    `
})
export class AppFooter {}
