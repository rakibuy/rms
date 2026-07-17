import { Component, inject, OnInit } from '@angular/core';
import { RouterModule } from '@angular/router';
import { AppSettingsService } from '@/app/core/services/app-settings.service';

@Component({
    selector: 'app-root',
    standalone: true,
    imports: [RouterModule],
    template: `<router-outlet></router-outlet>`
})
export class AppComponent implements OnInit {
    private settings = inject(AppSettingsService);

    ngOnInit(): void {
        this.settings.initSettings();
    }
}

