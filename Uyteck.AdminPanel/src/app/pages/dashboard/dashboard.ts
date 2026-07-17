import { Component } from '@angular/core';


@Component({
    selector: 'app-dashboard',
    imports: [],
    template: `
        <div class="grid grid-cols-12 gap-8">
           <h1 class="text-3xl font-bold mb-4 col-span-12">Welcome Dashboard</h1>
            <div class="col-span-12 xl:col-span-6">
               
            </div>
            <div class="col-span-12 xl:col-span-6">
                
            </div>
        </div>
    `
})
export class Dashboard {}
