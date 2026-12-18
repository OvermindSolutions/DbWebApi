// Entry point of the <script> bundle: installs on window.jQuery and exposes the core as window.DbWebApi.
import * as core from 'dbwebapi-client';
import { installDbWebApi } from './index';

declare global {
  interface Window { DbWebApi: typeof core & { installDbWebApi: typeof installDbWebApi } }
}

window.DbWebApi = { ...core, installDbWebApi };
const jq = (window as unknown as { jQuery?: JQueryStatic }).jQuery;
if (jq) installDbWebApi(jq);
