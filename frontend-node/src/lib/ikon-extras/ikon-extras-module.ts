import type { IkonUiModuleLoader, IkonUiRegistry } from '@ikonai/sdk-react-ui';
import { createChartResolver } from './components/ikon-chart';
import { createDatePickerResolver } from './components/ikon-date-picker';

export const loadIkonExtrasModule: IkonUiModuleLoader = () => [
  createChartResolver(),
  createDatePickerResolver(),
];

export function registerIkonExtrasModule(registry: IkonUiRegistry): void {
  registry.registerModule('ikon-extras', loadIkonExtrasModule);
}
