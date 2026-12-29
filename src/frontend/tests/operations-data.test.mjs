import test from "node:test";
import assert from "node:assert/strict";
import {filterResourceRows,normalizePage,statusLabel} from "../lib/operations-data.js";
test("normalizes mission pages with totalCount",()=>{const result=normalizePage({items:[{id:"1"}],page:2,pageSize:10,totalCount:21});assert.equal(result.total,21);assert.equal(result.page,2);assert.equal(result.items.length,1);});
test("normalizes request and case pages with total",()=>{assert.equal(normalizePage({items:[],total:8}).total,8);});
test("maps domain statuses to Arabic labels",()=>{assert.equal(statusLabel("AwaitingDocuments"),"بانتظار المستندات");assert.equal(statusLabel("UnknownState"),"UnknownState");});
test("filters records by identifiers, metadata and Arabic status",()=>{const rows=[{id:"1",primary:"MFA-2026-001",secondary:"Passport",meta:"YEM-SAN",status:"Submitted",href:"/"},{id:"2",primary:"CC-2026-002",secondary:"Birth certificate",meta:"YEM-ADN",status:"InReview",href:"/"}];assert.equal(filterResourceRows(rows,"Passport").length,1);assert.equal(filterResourceRows(rows,"قيد الدراسة").length,1);assert.equal(filterResourceRows(rows,"no-match").length,0);});
